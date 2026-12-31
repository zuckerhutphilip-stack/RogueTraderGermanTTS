#include "Worker.h"
#include <array>

int main() {
    HMODULE dll = LoadLibraryW(L"crispasr.dll");
    if (!dll) return 10;
    using Open = void* (__cdecl*)(const char*, const char*, int);
    using Set = int (__cdecl*)(void*, const char*);
    using Voice = int (__cdecl*)(void*, const char*, const char*);
    using Synth = float* (__cdecl*)(void*, const char*, int*);
    using Free = void (__cdecl*)(float*);
    using Close = void (__cdecl*)(void*);
    auto open = reinterpret_cast<Open>(GetProcAddress(dll,"crispasr_session_open_explicit"));
    auto language = reinterpret_cast<Set>(GetProcAddress(dll,"crispasr_session_set_source_language"));
    auto voice = reinterpret_cast<Voice>(GetProcAddress(dll,"crispasr_session_set_voice"));
    auto synth = reinterpret_cast<Synth>(GetProcAddress(dll,"crispasr_session_synthesize"));
    auto release = reinterpret_cast<Free>(GetProcAddress(dll,"crispasr_pcm_free"));
    auto close = reinterpret_cast<Close>(GetProcAddress(dll,"crispasr_session_close"));
    if (!open || !language || !voice || !synth || !release || !close) return 11;
    void* session = open("kokoro-de-hui-base-q8_0.gguf", "kokoro", 2);
    if (!session) return 12;
    if (language(session, "de") != 0) { close(session); return 13; }
    const std::array<const char*,4> voices = {
        "kokoro-voice-df_eva.gguf", "kokoro-voice-dm_bernd.gguf",
        "kokoro-voice-df_victoria.gguf", "kokoro-voice-dm_martin.gguf"
    };
    int current = -1;
    int result = 0;
    try {
        result = serve([&](Request request, const std::string& text) {
            if (request.speaker < 0 || request.speaker >= static_cast<int>(voices.size())) return Audio{};
            if (current != request.speaker) {
                if (voice(session, voices[request.speaker], nullptr) != 0) return Audio{};
                current = request.speaker;
            }
            int count = 0;
            float* pcm = synth(session, text.c_str(), &count);
            if (!pcm || count <= 0) { if (pcm) release(pcm); return Audio{}; }
            std::vector<float> samples(pcm, pcm + count);
            release(pcm);
            return Audio{24000, std::move(samples)};
        });
    } catch (const std::exception& e) {
        std::cerr << e.what();
        result = 14;
    }
    close(session);
    FreeLibrary(dll);
    return result;
}
