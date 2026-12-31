#pragma once
#include "PocketCommon.h"
inline Values states(ifstream& spec,ifstream* voice,size_t count,int prefix){
    Values v;
    while(prefix--)v.emplace_back(nullptr);
    int n=0;
    for(size_t i=0;i<count;++i){
        string type,fill; int rank;
        if(!(spec>>type>>fill>>rank)||rank<1||rank>6)throw runtime_error("rank");
        vector<int64_t> shape(rank);
        for(auto& d:shape)if(!(spec>>d)||d<0||d>100000)throw runtime_error("shape");
        if(type=="bool")v.push_back(tensor<bool>(shape,fill=="ones"));
        else if(type=="int64")v.push_back(tensor<int64_t>(shape,voice?n:0));
        else {
            auto t=tensor<float>(shape,fill=="nan"?NAN:0.f);
            if(voice && fill=="nan"){
                if(!voice->read((char*)&n,4)||n<1||n>500||shape!=vector<int64_t>{2,1,1000,16,64})throw runtime_error("cache");
                for(int k=0;k<2;++k)
                    if(!voice->read((char*)(t.GetTensorMutableData<float>()+k*1000*1024),n*1024*4))throw runtime_error("voice");
            }
            v.push_back(move(t));
        }
    }
    return v;
}

struct PocketRuntime {
    std::filesystem::path dir;
    Tokenizer tokenizer;
    Ort::Env env;
    Ort::SessionOptions opt;
    Net text,lm,flow,mimi;
    static Ort::SessionOptions options() {
        Ort::SessionOptions result; result.SetIntraOpNumThreads(3); return result;
    }
    explicit PocketRuntime(const std::filesystem::path& directory):
        dir(directory),tokenizer(dir),env(ORT_LOGGING_LEVEL_ERROR,"pocket"),opt(options()),
        text(env,opt,(dir/L"text_conditioner.onnx").c_str()),
        lm(env,opt,(dir/L"flow_lm_main_int8.onnx").c_str()),
        flow(env,opt,(dir/L"flow_lm_flow_int8.onnx").c_str()),
        mimi(env,opt,(dir/L"mimi_decoder_int8.onnx").c_str()) {}
    Audio generate(Request r,const string& raw) {
            Audio audio{24000,{}};
            auto ids=tokenizer.encode(raw);
            for(size_t start=0;start<ids.size();){
                size_t len=min<size_t>(50,ids.size()-start);
                ifstream spec(dir/"states.txt"),voice(dir/("voice"+to_string(r.speaker)+".bin"),ios::binary);
                auto a=states(spec,&voice,18,2),b=states(spec,nullptr,56,1);
                Values input;
                input.push_back(tensor<int64_t>({1,(int64_t)len},0));
                copy_n(ids.data()+start,len,input[0].GetTensorMutableData<int64_t>());
                a[0]=tensor<float>({1,0,32},0);a[1]=move(text.run(input)[0]);
                auto step=[&](){
                    auto y=lm.run(a);
                    for(size_t i=2;i<a.size();++i)a[i]=move(y.at(i));
                    return y;
                };
                step();
                a[0]=tensor<float>({1,1,32},NAN);a[1]=tensor<float>({1,0,1024},0);
                mt19937 gen(42);normal_distribution<float> noise(0,.8f);
                int stop=240;
                for(int frame=0;frame<stop;++frame){
                    auto y=step();
                    if(*y[1].GetTensorData<float>()>-4)stop=min(stop,frame+3);
                    Values f;f.push_back(move(y[0]));
                    f.push_back(tensor<float>({1,1},0));f.push_back(tensor<float>({1,1},0));
                    f.push_back(tensor<float>({1,32},0));
                    auto x=f[3].GetTensorMutableData<float>();
                    for(int i=0;i<32;++i)x[i]=noise(gen);
                    for(int j=0;j<4;++j){
                        *f[1].GetTensorMutableData<float>()=j*.25f;
                        *f[2].GetTensorMutableData<float>()=(j+1)*.25f;
                        auto delta=flow.run(f);
                        for(int i=0;i<32;++i)x[i]+=.25f*delta[0].GetTensorData<float>()[i];
                    }
                    copy_n(x,32,a[0].GetTensorMutableData<float>());
                    b[0]=tensor<float>({1,1,32},0);copy_n(x,32,b[0].GetTensorMutableData<float>());
                    auto decoded=mimi.run(b);
                    for(size_t i=1;i<b.size();++i)b[i]=move(decoded.at(i));
                    auto pcm=decoded[0].GetTensorData<float>();
                    audio.pcm.insert(audio.pcm.end(),pcm,pcm+decoded[0].GetTensorTypeAndShapeInfo().GetElementCount());
                }
                if(stop==240)throw runtime_error("no EOS");
                start+=len;
            }
            return audio;

    }
};
