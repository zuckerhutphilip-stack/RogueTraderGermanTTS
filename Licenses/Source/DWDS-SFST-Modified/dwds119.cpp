#include "dwds119.h"
#include "compact.h"
#include <memory>
#include <cstring>
#include <mutex>
#ifdef _WIN32
#include <windows.h>
#endif
struct Handle { std::unique_ptr<SFST::CompactTransducer> fst; std::mutex gate; };
int dwds119_abi(){return 1;}
void* dwds119_open(const char* path){try {if(!path)return nullptr;
#ifdef _WIN32
int n=MultiByteToWideChar(CP_UTF8,MB_ERR_INVALID_CHARS,path,-1,nullptr,0); if(!n)return nullptr; std::wstring w(n,L'\0'); if(!MultiByteToWideChar(CP_UTF8,MB_ERR_INVALID_CHARS,path,-1,&w[0],n))return nullptr; FILE* f=_wfopen(w.c_str(),L"rb");
#else
FILE* f=fopen(path,"rb");
#endif
if(!f)return nullptr; std::unique_ptr<FILE,decltype(&fclose)> file(f,&fclose); auto h=std::unique_ptr<Handle>(new Handle); h->fst.reset(new SFST::CompactTransducer(f)); h->fst->both_layers=false; h->fst->simplest_only=false; return h.release(); }catch(...){return nullptr;}}
int dwds119_analyze(void* handle,const char* word,char* output,int capacity){try{if(!handle||!word||!output||capacity<0||strlen(word)>512)return -1; auto h=static_cast<Handle*>(handle); std::lock_guard<std::mutex> lock(h->gate); std::vector<char> input(word,word+strlen(word)+1); std::vector<SFST::CAnalysis> analyses; h->fst->analyze_string(input.data(),analyses); std::string result; for(auto& a:analyses){auto s=h->fst->print_analysis(a); if(s.find('\n')!=std::string::npos)return -1; if(!result.empty())result+='\n'; result+=s; if(result.size()>static_cast<size_t>(capacity))return -2;} memcpy(output,result.data(),result.size()); return static_cast<int>(result.size());}catch(...){return -1;}}
void dwds119_close(void* h){delete static_cast<Handle*>(h);}
