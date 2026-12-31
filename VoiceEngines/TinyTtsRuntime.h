#pragma once
#define NOMINMAX
#include <onnxruntime_cxx_api.h>
#include "Phonemes.h"
#include <fstream>
#include <complex>
#include <array>
#include <algorithm>
#include <random>
using namespace std;
constexpr int N=1024,H=256,K=N/2+1;
constexpr double tau=6.283185307179586;
#ifndef TINY_TREBLE_DB
#define TINY_TREBLE_DB -6.
#endif
using Frame=array<complex<double>,N>;
void transform(Frame& a,bool inverse){
    for(int i=1,j=0;i<N;++i){
        int bit=N/2;
        for(;j&bit;bit>>=1)j^=bit;
        j^=bit;
        if(i<j)swap(a[i],a[j]);
    }
    for(int len=2;len<=N;len*=2){
        auto step=polar(1.,(inverse?tau:-tau)/len);
        for(int i=0;i<N;i+=len){
            complex<double> w=1;
            for(int j=0;j<len/2;++j){
                auto x=a[i+j],y=a[i+j+len/2]*w;
                a[i+j]=x+y;a[i+j+len/2]=x-y;w*=step;
            }
        }
    }
}
template<class T> Ort::Value tensor(vector<int64_t> shape,vector<T>& data){
    return Ort::Value::CreateTensor<T>(Ort::MemoryInfo::CreateCpu(OrtArenaAllocator,OrtMemTypeDefault),data.data(),data.size(),shape.data(),shape.size());
}

#include <filesystem>
inline GermanIpa& tinyIpa(const wchar_t* directory) {
    static GermanIpa ipa(directory);
    return ipa;
}
struct TinyRuntime {
    std::filesystem::path dir;
    GermanIpa& ipa;
    unordered_map<string,int> vocab;
    Ort::Env env;
    Ort::SessionOptions opt;
    Ort::Session am,voc;
    array<double,N> window;
    static Ort::SessionOptions options() {
        Ort::SessionOptions o; o.SetIntraOpNumThreads(2); return o;
    }
    explicit TinyRuntime(const wchar_t* directory):
        dir(directory),ipa(tinyIpa(directory)),env(ORT_LOGGING_LEVEL_ERROR,"TinyTTS"),
        opt(options()),am(env,(dir/L"am.int8.onnx").c_str(),opt),
        voc(env,(dir/L"voc.int8.onnx").c_str(),opt) {
        ifstream file(dir/"symbols.tsv"); string line;
        while(getline(file,line)) {
            auto tab=line.find('\t');
            vocab.emplace(line.substr(0,tab),stoi(line.substr(tab+1)));
        }
        for(int i=0;i<N;++i) window[i]=.5-.5*cos(tau*i/N);
    }
    Audio generate(Request r,const string& text) {

            if(r.speaker<0||r.speaker>=21||r.emotion<0||r.emotion>256)return Audio{};
            vector<int64_t> ids,spk{r.speaker},lang{1};
            for(size_t start=0;start<text.size();){
                auto end=text.find_first_of(",.?!;:",start);
                if(end==string::npos)end=text.size();
                if(end>start){
                    if(start)ids.push_back(vocab.at(" "));
                    auto s=ipa.read(text.substr(start,end-start));
                    for(size_t i=0;i<s.size();){
                        size_t j=i+1;
                        while(j<s.size()&&(s[j]&192)==128)++j;
                        auto unit=s.substr(i,j-i);
                        if(vocab.count(unit))ids.push_back(vocab.at(unit));
                        i=j;
                    }
                }
                if(end<text.size() && vocab.count(text.substr(end,1)))ids.push_back(vocab.at(text.substr(end,1)));
                start=end+1;
            }
            int64_t len=ids.size();
            if(len<1||len>510)return Audio{};
            vector<float> style(59),noise(len*3);
            if(r.emotion){
                ifstream st(dir/"styles.bin",ios::binary);
                st.seekg((r.emotion-1)*59*4);
                if(!st.read((char*)style.data(),59*4))return Audio{};
            }
            mt19937 gen(42);normal_distribution<float> normal(0,.4f);
            for(auto& x:noise)x=normal(gen);
            const char* names[]={"phonemes","speaker","language","style","noise"};
            const char* params[]={"mel","f0"};
            Ort::Value args[]={tensor({1,len},ids),tensor({1},spk),tensor({1},lang),tensor({1,59},style),tensor({1,len,3},noise)};
            auto features=am.Run(Ort::RunOptions{nullptr},names,args,5,params,2);
            int64_t n=features[1].GetTensorTypeAndShapeInfo().GetElementCount();
            if(n<2||n>5000)return Audio{};
            auto pitch=features[1].GetTensorData<float>();
            int size=int((n-1)*H+N);
            vector<float> real(K*n),imag(K*n);
            vector<double> src(size),samples(size),weight(size);
            // Match the reference vocoder's band-limited harmonic source.
            // Its STFT expects a pulse train, with each harmonic at 1/256.
            const int length=int((n-1)*H);
            vector<double> held(n),voiced(n),pulse(length);
            int previous=-1;
            for(int j=0;j<n;++j){
                voiced[j]=pitch[j]>1.f ? 1. : 0.;
                if(voiced[j])previous=j;
                held[j]=previous>=0 ? pitch[previous] : 0.;
            }
            // Before the first voiced frame, use the next voiced pitch.
            for(int j=int(n)-2;j>=0;--j)
                if(held[j]==0.)held[j]=held[j+1];
            double phase=0.;
            for(int t=0;t<length;++t){
                int left=t/H, right=min(left+1,int(n-1));
                double fraction=(t%H)/double(H);
                double hz=held[left]+(held[right]-held[left])*fraction;
                double gate=voiced[left]+(voiced[right]-voiced[left])*fraction;
                phase=fmod(phase+tau*hz/24000.,tau);
                double harmonics=max(1.,ceil(12000./max(hz,20.))-1.);
                double denominator=sin(phase/2.);
                double value=abs(denominator)<1e-4 ? harmonics
                    : sin((harmonics+.5)*phase)/(2.*denominator)-.5;
                pulse[t]=value*gate/256.;
            }
            // Centered STFT uses reflected padding at both ends.
            for(int t=0;t<size;++t){
                int period=2*(length-1);
                int index=(t-N/2)%period;
                if(index<0)index+=period;
                if(index>=length)index=period-index;
                src[t]=pulse[index];
            }
            Frame a;
            for(int j=0;j<n;++j){
                for(int i=0;i<N;++i)a[i]=src[j*H+i]*window[i];
                transform(a,false);
                for(int k=0;k<K;++k){real[k*n+j]=float(a[k].real());imag[k*n+j]=float(a[k].imag());}
            }
            const char* in[]={"mel","f0","src_re","src_im"};
            const char* out[]={"real","imag"};
            features.push_back(tensor({1,K,n},real));features.push_back(tensor({1,K,n},imag));
            auto y=voc.Run(Ort::RunOptions{nullptr},in,features.data(),4,out,2);
            for(auto& v:y)if(v.GetTensorTypeAndShapeInfo().GetElementCount()!=real.size())return Audio{};
            auto re=y[0].GetTensorData<float>(),im=y[1].GetTensorData<float>();
            for(int j=0;j<n;++j){
                for(int k=0;k<K;++k)a[k]={re[k*n+j],im[k*n+j]};
                for(int k=K;k<N;++k)a[k]=conj(a[N-k]);
                transform(a,true);
                for(int i=0;i<N;++i){
                    samples[j*H+i]+=a[i].real()*window[i]/N;
                    weight[j*H+i]+=window[i]*window[i];
                }
            }
            Audio audio{24000,{}};
            for(int t=N/2;t<size-N/2;++t){
                double x=samples[t]/max(1e-6,weight[t]);
                audio.pcm.push_back(float(x));
            }
            // Gentle high shelf: retain the harmonic reconstruction while
            // reducing the upper treble around a 4 kHz transition.
            const double A=pow(10.,TINY_TREBLE_DB/40.), w0=tau*4000./24000.;
            const double c=cos(w0), beta=2.*sqrt(A)*sin(w0)/sqrt(2.);
            const double a0=(A+1.)-(A-1.)*c+beta;
            const double b0=A*((A+1.)+(A-1.)*c+beta)/a0;
            const double b1=-2.*A*((A-1.)+(A+1.)*c)/a0;
            const double b2=A*((A+1.)+(A-1.)*c-beta)/a0;
            const double a1=2.*((A-1.)-(A+1.)*c)/a0;
            const double a2=((A+1.)-(A-1.)*c-beta)/a0;
            double z1=0.,z2=0.,peak=1e-6;
            for(float& sample:audio.pcm){
                double x=sample, y=b0*x+z1;
                z1=b1*x-a1*y+z2;z2=b2*x-a2*y;
                sample=float(y);peak=max(peak,abs(y));
            }
            for(float& x:audio.pcm)x*=float(.89/peak);
            return audio;

    }
};
