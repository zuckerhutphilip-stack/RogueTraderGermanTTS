#include "PocketRuntime.h"
#include <memory>

struct PocketContext {
    PocketRuntime runtime;
    Audio output;
    explicit PocketContext(const wchar_t* directory): runtime(directory) {}
};

extern "C" __declspec(dllexport) void* pocket_open(const wchar_t* directory) {
    try { return directory ? new PocketContext(directory) : nullptr; }
    catch (...) { return nullptr; }
}
extern "C" __declspec(dllexport) void pocket_close(void* ctx) {
    delete static_cast<PocketContext*>(ctx);
}
extern "C" __declspec(dllexport) int pocket_run(void* ctx,const char* text,int speaker,const float** data) {
    if(!ctx || !text || !data || speaker<0) return 0;
    try {
        auto& state=*static_cast<PocketContext*>(ctx);
        state.output=state.runtime.generate(Request{speaker,0,1.0f,0},text);
        if(state.output.pcm.empty() || state.output.pcm.size()>24000*90) return 0;
        for(float x:state.output.pcm) if(!std::isfinite(x)) return 0;
        *data=state.output.pcm.data();
        return static_cast<int>(state.output.pcm.size());
    } catch (...) { return 0; }
}
