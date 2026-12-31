#include "TinyTtsRuntime.h"
using Runtime=TinyRuntime;
#include <mutex>

namespace {
    std::mutex gate;
    struct Context {
        Runtime runtime;
        Audio audio{0,{}};
        explicit Context(const wchar_t* directory):runtime(directory) {}
    };
}
extern "C" __declspec(dllexport) void* ipa_open(const wchar_t* directory) noexcept {
    try {
        if(!directory)return nullptr;
        std::lock_guard<std::mutex> lock(gate);
        return new Context(directory);
    } catch(...) {return nullptr;}
}
extern "C" __declspec(dllexport) void ipa_close(void* ctx) noexcept {
    std::lock_guard<std::mutex> lock(gate);
    delete static_cast<Context*>(ctx);
}
extern "C" __declspec(dllexport) int ipa_run(void* ctx,const char* text,int speaker,int emotion,
                                             float speed,const float** data,int* rate) noexcept {
    if(!ctx || !text || !data || !rate || speed<.6f || speed>1.5f)return 0;
    try {
        std::lock_guard<std::mutex> lock(gate);
        auto& state=*static_cast<Context*>(ctx);
        state.audio=state.runtime.generate(Request{speaker,emotion,speed,0},text);
        if(state.audio.rate<8000 || state.audio.rate>48000 ||
           state.audio.pcm.empty() || state.audio.pcm.size()>state.audio.rate*90) return 0;
        for(float x:state.audio.pcm)if(!std::isfinite(x))return 0;
        *data=state.audio.pcm.data(); *rate=state.audio.rate;
        return int(state.audio.pcm.size());
    } catch(...) {return 0;}
}
