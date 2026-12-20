#include "udpipe.h"
#include <sstream>
#include <fstream>
#include <filesystem>
#include <cstdlib>
#include <cstring>
#include <mutex>
using namespace ufal::udpipe;
#ifdef _WIN32
#define EXPORT119 __declspec(dllexport)
#else
#define EXPORT119 __attribute__((visibility("default")))
#endif
static std::mutex gate119;
extern "C" {
EXPORT119 void* rt119_load(const char* path) noexcept {
 try {
  if(!path) return nullptr;
  std::lock_guard<std::mutex> guard(gate119);
  // UTF-8 from C# converted to native path (wide on Windows).
  std::ifstream in(std::filesystem::u8path(path),std::ios::binary);
  if(!in) return nullptr;
  return model::load(in);
 }catch(...){return nullptr;}
}
EXPORT119 void rt119_delete(void* m) noexcept {
 try{std::lock_guard<std::mutex> guard(gate119);delete static_cast<model*>(m);}catch(...){}
}
EXPORT119 char* rt119_process(void* m,const char* text) noexcept {
 try {
  if(!m||!text) return nullptr;
  std::lock_guard<std::mutex> guard(gate119);
  pipeline p(static_cast<model*>(m),"tokenize",pipeline::DEFAULT,pipeline::DEFAULT,"conllu");
  std::istringstream in(text);std::ostringstream out;std::string error;
  if(!p.process(in,out,error))return nullptr;
  auto s=out.str();auto r=static_cast<char*>(std::malloc(s.size()+1));
  if(r)std::memcpy(r,s.c_str(),s.size()+1);
  return r;
 }catch(...){return nullptr;}
}
EXPORT119 void rt119_free(void* p) noexcept {std::free(p);}
}
