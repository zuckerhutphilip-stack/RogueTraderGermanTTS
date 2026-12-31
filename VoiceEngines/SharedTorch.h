#pragma once
#include <filesystem>
#include <fstream>
#include <iomanip>
#include <sstream>
#include <limits>

// Read the shared-file format without materializing another copy on disk.
inline torch::jit::Module loadSharedTorch(const std::filesystem::path& path)
{
    namespace fs=std::filesystem;
    if(fs::exists(path))return torch::jit::load(path.string());
    std::ifstream manifest(path.string()+".rtshared");
    std::string magic;
    uint64_t size=0,count=0;
    if(!(manifest>>magic>>size>>count) || magic!="RTSHARED1" || size>1024ull*1024*1024 || count>100000)
        throw std::runtime_error("Invalid shared model manifest");
    const auto shared=fs::weakly_canonical(fs::current_path()/".."/".."/"Shared");
    std::string bytes(static_cast<size_t>(size),'\0');
    uint64_t next=0;
    for(uint64_t i=0;i<count;i++)
    {
        uint64_t dest=0,length=0,offset=0;
        std::string name;
        if(!(manifest>>dest>>length>>offset>>std::quoted(name)) || dest!=next || length>size-next)
            throw std::runtime_error("Invalid shared model range");
        auto file=fs::weakly_canonical(fs::current_path()/name);
        auto relative=file.lexically_relative(shared);
        if(relative.empty() || relative.is_absolute() || *relative.begin()=="..")
            throw std::runtime_error("Invalid shared model path");
        std::ifstream input(file,std::ios::binary);
        if(!input || offset>static_cast<uint64_t>((std::numeric_limits<std::streamoff>::max)()))
            throw std::runtime_error("Shared model part missing");
        input.seekg(static_cast<std::streamoff>(offset));
        if(!input.read(bytes.data()+static_cast<size_t>(dest),static_cast<std::streamsize>(length)))
            throw std::runtime_error("Shared model part truncated");
        next+=length;
    }
    if(next!=size)throw std::runtime_error("Incomplete shared model");
    std::istringstream input(bytes,std::ios::binary);
    return torch::jit::load(input);
}
