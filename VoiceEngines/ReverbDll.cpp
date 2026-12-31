#include "audiocpp.h"
#include <memory>
#include <stdexcept>
#include <cmath>

namespace {
void check(audiocpp_status status) {
    if (status) throw std::runtime_error("AudioCpp operation failed");
}
struct Voice {
    std::unique_ptr<audiocpp_registry,decltype(&audiocpp_registry_free)> registry{nullptr,audiocpp_registry_free};
    std::unique_ptr<audiocpp_model,decltype(&audiocpp_model_free)> model{nullptr,audiocpp_model_free};
    std::unique_ptr<audiocpp_session,decltype(&audiocpp_session_free)> session{nullptr,audiocpp_session_free};
    std::unique_ptr<audiocpp_result,decltype(&audiocpp_result_free)> result{nullptr,audiocpp_result_free};
    explicit Voice(const char* path) {
        audiocpp_registry* r=nullptr;
        check(audiocpp_registry_create(nullptr,&r));
        registry.reset(r);
        audiocpp_model_config config{};
        config.family_hint="reverb";
        audiocpp_model* m=nullptr;
        check(audiocpp_model_load(r,path,&config,nullptr,&m));
        model.reset(m);
        audiocpp_session* s=nullptr;
        audiocpp_backend_config device{"vulkan",0,4};
        check(audiocpp_session_create(m,"tts","offline",&device,nullptr,&s));
        session.reset(s);
    }
};
}
#define API extern "C" __declspec(dllexport)
API void* rt_open(const char* path) noexcept {
    try { return path ? new Voice(path) : nullptr; } catch (...) { return nullptr; }
}
API void rt_close(void* ctx) noexcept { delete static_cast<Voice*>(ctx); }
// Output belongs to the session until the next call or close.
API int rt_speak(void* ctx,int speaker,const char* text,const float** pcm,int* rate) noexcept {
    if (!ctx || !text || !*text || !pcm || !rate || speaker<0 || speaker>1) return -1;
    try {
        auto& v=*static_cast<Voice*>(ctx);
        v.result.reset();
        std::unique_ptr<audiocpp_request,decltype(&audiocpp_request_free)> req(audiocpp_request_create(),audiocpp_request_free);
        if (!req) return -2;
        check(audiocpp_request_set_text(req.get(),text,"de"));
        check(audiocpp_request_set_option(req.get(),"voice_id",speaker?"de_male_standard":"de_female_standard"));
        audiocpp_result* result=nullptr;
        check(audiocpp_session_run(v.session.get(),req.get(),&result));
        v.result.reset(result);
        size_t count=0;
        int channels=0;
        check(audiocpp_result_audio(result,pcm,&count,rate,&channels));
        if (channels!=1 || !*pcm || *rate<8000 || *rate>48000 || !count || count>90u*(*rate)) return -3;
        return static_cast<int>(count);
    } catch (...) { return -4; }
}
