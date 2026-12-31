#define NOMINMAX
#define ORT_API_MANUAL_INIT
#include <windows.h>
#include <onnxruntime_cxx_api.h>
#include <filesystem>
#include <random>
#include <vector>
#include <cmath>
#include <algorithm>
#include <mutex>
#include <stdexcept>
namespace {
using namespace std;
using P=filesystem::path;
using V=Ort::Value;
using F=vector<float>;
void require(bool ok){if(!ok)throw runtime_error("BlueV3 graph contract");}
// The managed owner retains the runtime until all native sessions are closed.
using ApiBase=decltype(&OrtGetApiBase);
void init(ApiBase base){
    static once_flag once;
    call_once(once,[&]{
        auto api=base()->GetApi(ORT_API_VERSION);
        require(api!=nullptr);
        Ort::InitApi(api);
    });
}
struct Blue {
    Ort::Env env{ORT_LOGGING_LEVEL_ERROR,"BlueV3"};
    Ort::MemoryInfo mem=Ort::MemoryInfo::CreateCpu(OrtArenaAllocator,OrtMemTypeDefault);
    Ort::Session dp{nullptr},enc{nullptr},flow{nullptr},voc{nullptr};
    F audio;
    Blue(const P& folder){
        Ort::SessionOptions opt;
        opt.SetIntraOpNumThreads(2);
        opt.SetInterOpNumThreads(1);
        auto load=[&](const wchar_t* name){return Ort::Session(env,(folder/name).c_str(),opt);};
        dp=load(L"duration_predictor_style.onnx");
        enc=load(L"text_encoder.onnx");
        flow=load(L"vector_estimator.onnx");
        voc=load(L"vocoder.onnx");
        require(flow.GetInputCount()==8 && voc.GetInputTypeInfo(0).GetTensorTypeAndShapeInfo().GetShape().at(1)==144);
    }
    template<class T> V tensor(T* data,initializer_list<int64_t> shape){
        size_t n=1;
        for(auto d:shape)n*=d;
        return V::CreateTensor<T>(mem,data,n,shape.begin(),shape.size());
    }
    template<size_t N> V run(Ort::Session& s,const char*const(&names)[N],V(&input)[N],const char* out){
        auto result=s.Run(Ort::RunOptions{nullptr},names,input,N,&out,1);
        return move(result[0]);
    }
    void render(int64_t* ids,int64_t n,float* style,float* pace,float scale,unsigned seed){
        require(n>0 && n<=300 && scale>0 && isfinite(scale));
        F mask(n,1.f);
        V d[]={tensor(ids,{1,n}),tensor(pace,{1,8,16}),tensor(mask.data(),{1,1,n})};
        auto duration=run(dp,{"text_ids","style_dp","text_mask"},d,"duration");
        require(duration.GetTensorTypeAndShapeInfo().GetElementCount()==1);
        float secs=*duration.GetTensorData<float>()/scale;
        require(secs>0 && secs<=90);
        int64_t frames=(int(secs*44100.0)+3071)/3072;
        require(frames>0);
        V t[]={move(d[0]),tensor(style,{1,50,256}),move(d[2])};
        auto embedding=run(enc,{"text_ids","style_ttl","text_mask"},t,"text_emb");
        F noise(144*frames), latentMask(frames,1.f);
        // Same MT19937 uniform pairs and polar normal order as the reference.
        mt19937 gen(seed);
        auto uni=[&](){auto a=gen()>>5;auto b=gen()>>6;return (a*67108864.0+b)/9007199254740992.0;};
        for(size_t i=0;i<noise.size();i+=2){
            double x,y,r;
            do{x=2*uni()-1;y=2*uni()-1;r=x*x+y*y;}while(r>=1||r==0);
            auto factor=sqrt(-2*log(r)/r);
            noise[i]=float(y*factor); noise[i+1]=float(x*factor);
        }
        float step=0,total=8,cfg=4;
        V args[]={tensor(noise.data(),{1,144,frames}),move(embedding),move(t[1]),tensor(latentMask.data(),{1,1,frames}),move(t[2]),tensor(&step,{1}),tensor(&total,{1}),tensor(&cfg,{1})};
        for(;step<total;step+=1)
            args[0]=run(flow,{"noisy_latent","text_emb","style_ttl","latent_mask","text_mask","current_step","total_step","cfg_scale"},args,"denoised_latent");
        V latent[]={move(args[0])};
        auto wave=run(voc,{"latent"},latent,"waveform");
        size_t count=wave.GetTensorTypeAndShapeInfo().GetElementCount();
        require(count>0 && count<=90*44100);
        auto data=wave.GetTensorData<float>();
        audio.assign(data,data+count);
        float peak=0;
        for(float x:audio){require(isfinite(x));peak=max(peak,abs(x));}
        require(peak>0);
        if(peak>.95f)for(auto& x:audio)x*=.95f/peak;
    }
};
}
#define API extern "C" __declspec(dllexport)
API void* blue_open(ApiBase runtime,const wchar_t* models) noexcept {
    try{if(runtime && models){init(runtime);return new Blue(models);}}catch(...){}
    return nullptr;
}
API void blue_close(void* ctx) noexcept {delete static_cast<Blue*>(ctx);}
// Fixed BlueV3 style dimensions. Buffer lifetime ends on next render or close.
API int blue_run(void* ctx,int64_t* ids,int n,float* style,int ns,float* pace,int np,float scale,unsigned seed,const float** out) noexcept {
    if(!ctx||!ids||!style||!pace||!out||ns!=12800||np!=128)return -1;
    try{
        auto& b=*static_cast<Blue*>(ctx);
        b.render(ids,n,style,pace,scale,seed);
        *out=b.audio.data(); return int(b.audio.size());
    }catch(...){return -2;}
}
