#include "KaleRuntime.h"
struct KaleContext {
    KaleRuntime runtime;
    vector<float> audio;
    explicit KaleContext(const wchar_t* dir):runtime(dir) {}
};
extern "C" __declspec(dllexport) void* kale_open(const wchar_t* dir) noexcept {
    try {return dir ? new KaleContext(dir) : nullptr;} catch(...) {return nullptr;}
}
extern "C" __declspec(dllexport) void kale_close(void* ctx) noexcept {delete static_cast<KaleContext*>(ctx);}
extern "C" __declspec(dllexport) int kale_run(void* ctx,const char* text,int speaker,const float** data) noexcept {
    if(!ctx || !text || !data)return 0;
    try {
        static mutex gate;
        lock_guard<mutex> lock(gate);
        torch::NoGradGuard guard;
        auto& state=*static_cast<KaleContext*>(ctx);
        auto audio=state.runtime.generate(Request{speaker,0,1.0f,0},text);
        if(audio.rate!=24000 || audio.pcm.empty() || audio.pcm.size()>24000*90)return 0;
        state.audio=move(audio.pcm);
        *data=state.audio.data();
        return int(state.audio.size());
    } catch(...) {return 0;}
}
