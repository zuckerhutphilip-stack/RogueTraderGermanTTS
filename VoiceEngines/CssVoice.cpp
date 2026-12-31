#include <torch/script.h>
#include <ATen/Parallel.h>
#include <fstream>
#include "Worker.h"
using namespace std;
int main(){
    try{
        at::set_num_threads(3);
        torch::NoGradGuard guard;
        auto model=torch::jit::load("css.pt");
        model.eval();
        unordered_map<string,int> vocab;
        ifstream file("symbols.tsv");string line;
        while(getline(file,line)){
            auto tab=line.find('\t');
            vocab.emplace(line.substr(0,tab),stoi(line.substr(tab+1)));
        }
        return serve([&](Request r,const string& text){
            if(r.speaker!=0)return Audio{};
            vector<int64_t> ids;
            for(size_t i=0;i<text.size();){
                unsigned char c=text[i];
                auto symbol=text.substr(i,c<128?1:c<224?2:c<240?3:4);
                i+=symbol.size();
                if(symbol=="„"||symbol=="‟")symbol="\"";
                if(symbol=="X")symbol="x";
                if(symbol=="’")symbol="'";
                if(symbol=="ẞ")symbol="ß";
                if(!vocab.count(symbol)){if(c>=128)continue;symbol=" ";}
                int v=vocab.at(symbol);
                if(v!=1||(!ids.empty()&&ids.back()!=1))ids.push_back(v);
            }
            if(!ids.empty()&&ids.back()==1)ids.pop_back();
            if(ids.empty()||ids.size()>160)return Audio{};
            auto mono=model.forward({torch::tensor(ids).unsqueeze(0)}).toTensor().contiguous();
            auto p=mono.data_ptr<float>();
            return Audio{22050,vector<float>(p,p+mono.numel())};
        });
    }catch(const exception& e){cerr<<e.what();return 10;}
}
