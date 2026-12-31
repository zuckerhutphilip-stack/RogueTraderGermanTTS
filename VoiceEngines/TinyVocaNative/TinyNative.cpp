#define main tiny_legacy_main
#include "../TinyVoca.cpp"
#undef main
#include <filesystem>
#include <memory>
#include <mutex>
struct Tiny {
    torch::jit::Module model;
    Frontend front;
    vector<float> audio;
    mutex gate;
    explicit Tiny(const wchar_t* dir)
      :model(torch::jit::load((filesystem::path(dir)/L"tiny6.pt").string())),front(dir) {model.eval();}
};
#define API extern "C" __declspec(dllexport)
API void* tiny_open(const wchar_t* dir) noexcept {
    try { if(!dir)return nullptr;return new Tiny(dir); } catch(...) {return nullptr;}
}
API void tiny_close(void* ctx) noexcept {delete static_cast<Tiny*>(ctx);}
API int tiny_run(void* ctx,const char* text,int speaker,int emotion,const float** out) noexcept {
    if(!ctx||!text||!out||speaker<0||speaker>73||speaker==3||emotion<0||emotion>7)return -1;
    try {
        auto& t=*static_cast<Tiny*>(ctx);
        lock_guard<mutex> lock(t.gate);
        torch::NoGradGuard guard;
        vector<int64_t> ids,stress;
        t.front.encode(text,ids,stress);
        if(ids.size()<3||ids.size()>510)return -2;
        auto audio=t.model.forward({torch::tensor(ids).unsqueeze(0),torch::tensor(stress).unsqueeze(0),
            torch::tensor({int64_t(speaker)},torch::kInt64),torch::tensor({int64_t(emotion)},torch::kInt64)}).toTensor().contiguous();
        auto n=audio.numel();
        if(n<=0||n>24000*90)return -3;
        auto p=audio.data_ptr<float>();
        t.audio.assign(p,p+n);
        *out=t.audio.data();
        return int(n);
    } catch(...) {return -4;}
}
