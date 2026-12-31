#include "OnnxVoice.h"
struct KaleOnnx : OnnxBase {
    KaleFrontend front;
    vector<float> noise;
    explicit KaleOnnx(const wchar_t* dir):OnnxBase(dir,L"kale.onnx"),front(dir),noise(1800*600) {
        mt19937 gen(20261120);
        normal_distribution<float> normal(0,1);
        for(auto& x:noise)x=normal(gen);
    }
};
API void* kale_open(const wchar_t* dir) noexcept {
    try{return dir?new KaleOnnx(dir):nullptr;}catch(...){return nullptr;}
}
API void kale_close(void* ctx) noexcept {delete static_cast<KaleOnnx*>(ctx);}
API int kale_run(void* ctx,const char* text,int speaker,const float** out) noexcept {
    if(!ctx||!text||!out||speaker<0||speaker>3)return 0;
    try{
        auto& t=*static_cast<KaleOnnx*>(ctx);
        lock_guard<mutex> lock(t.gate);
        auto ids=t.front.encode(text);
        if(ids.size()<3||ids.size()>510)return 0;
        int64_t shape[]={1,int64_t(ids.size())},single[]={1},sp=speaker;
        int64_t ns[]={1,int64_t(t.noise.size())};
        vector<Ort::Value> inputs;
        inputs.emplace_back(Ort::Value::CreateTensor<int64_t>(t.memory,ids.data(),ids.size(),shape,2));
        inputs.emplace_back(Ort::Value::CreateTensor<int64_t>(t.memory,&sp,1,single,1));
        inputs.emplace_back(Ort::Value::CreateTensor<float>(t.memory,t.noise.data(),t.noise.size(),ns,2));
        const char* names[]={"ids","speaker","noise"};
        const char* outputs[]={"audio"};
        auto result=t.session->Run(Ort::RunOptions{nullptr},names,inputs.data(),inputs.size(),outputs,1);
        t.read(result[0]);*out=t.audio.data();return int(t.audio.size());
    }catch(...){return 0;}
}