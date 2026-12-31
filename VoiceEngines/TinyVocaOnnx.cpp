#include "OnnxVoice.h"
struct TinyOnnx : OnnxBase {
    TinyFrontend front;
    explicit TinyOnnx(const wchar_t* dir):OnnxBase(dir,L"tiny6.onnx"),front(dir){}
};
API void* tiny_open(const wchar_t* dir) noexcept {
    try{return dir?new TinyOnnx(dir):nullptr;}catch(...){return nullptr;}
}
API void tiny_close(void* ctx) noexcept {delete static_cast<TinyOnnx*>(ctx);}
API int tiny_run(void* ctx,const char* text,int speaker,int emotion,const float** out) noexcept {
    if(!ctx||!text||!out||speaker<0||speaker>73||speaker==3||emotion<0||emotion>7)return -1;
    try {
        auto& t=*static_cast<TinyOnnx*>(ctx);
        lock_guard<mutex> lock(t.gate);
        vector<int64_t> ids,stress;
        t.front.encode(text,ids,stress);
        if(ids.size()<3||ids.size()>510)return -2;
        int64_t shape[]={1,int64_t(ids.size())},single[]={1},sp=speaker,em=emotion;
        vector<Ort::Value> inputs;
        inputs.emplace_back(Ort::Value::CreateTensor<int64_t>(t.memory,ids.data(),ids.size(),shape,2));
        inputs.emplace_back(Ort::Value::CreateTensor<int64_t>(t.memory,stress.data(),stress.size(),shape,2));
        inputs.emplace_back(Ort::Value::CreateTensor<int64_t>(t.memory,&sp,1,single,1));
        inputs.emplace_back(Ort::Value::CreateTensor<int64_t>(t.memory,&em,1,single,1));
        const char* names[]={"tokens","stress","speaker","emotion"};
        const char* outputs[]={"audio"};
        auto result=t.session->Run(Ort::RunOptions{nullptr},names,inputs.data(),inputs.size(),outputs,1);
        t.read(result[0]);*out=t.audio.data();return int(t.audio.size());
    }catch(...){return -4;}
}