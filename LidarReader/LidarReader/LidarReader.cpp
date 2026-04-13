// LidarReader.cpp : This file contains the 'main' function. Program execution begins and ends there.
//

#include <iostream>
#include <fstream>
#include <json.hpp>
#include "pavo_driver.h"
#include "pavo_types.h"
#define _WIN32_WINNT 0x0600
#include <winsock2.h>
#include <ws2tcpip.h>
#include <windows.h>
#include <string>

#pragma comment(lib, "ws2_32.lib")

using namespace pavo;

struct ClusterConfig
{
    int unity_port;
    double distance_min_cm;
    double distance_max_cm;
    double distance_diff_cm;
    double angle_diff_deg;
    std::string lidar1_ip;
    std::string lidar2_ip;
};

struct UdpSender
{
    SOCKET sock = INVALID_SOCKET;
    sockaddr_in remote{};
};

bool init_udp_sender(UdpSender& sender,
    const char* remote_ip,
    int remote_port,
    int local_port)
{
    WSADATA wsa;
    if (WSAStartup(MAKEWORD(2, 2), &wsa) != 0)
    {
        std::cerr << "WSAStartup failed\n";
        return false;
    }

    sender.sock = socket(AF_INET, SOCK_DGRAM, IPPROTO_UDP);
    if (sender.sock == INVALID_SOCKET)
    {
        std::cerr << "socket failed\n";
        return false;
    }

    // bind local port
    sockaddr_in local{};
    local.sin_family = AF_INET;
    local.sin_port = htons(local_port);
    local.sin_addr.s_addr = INADDR_ANY;
    bind(sender.sock, (sockaddr*)&local, sizeof(local));

    // resolve IP (KHÔNG inet_addr, KHÔNG inet_pton)
    addrinfo hints{}, * res = nullptr;
    hints.ai_family = AF_INET;
    hints.ai_socktype = SOCK_DGRAM;

    if (getaddrinfo(remote_ip, nullptr, &hints, &res) != 0)
    {
        std::cerr << "getaddrinfo failed\n";
        return false;
    }

    sender.remote = *(sockaddr_in*)res->ai_addr;
    sender.remote.sin_port = htons(remote_port);

    freeaddrinfo(res);

    return true;
}

bool udp_send(UdpSender& sender, const void* data, int size)
{
    return sendto(sender.sock,
        (const char*)data,
        size,
        0,
        (sockaddr*)&sender.remote,
        sizeof(sender.remote)) != SOCKET_ERROR;
}

struct Cluster
{
    std::vector<pavo_response_scan_t> points;
};

struct ClusterXY
{
    std::vector<pavo_response_pcd_t> points;
};

#pragma pack(push, 1)
struct LidarPointPacket
{
    uint8_t lidar_id;   // 1 hoặc 2
    double x;            
    double y;            
};
#pragma pack(pop)

struct LidarContext
{
    int lidar_id;
    std::string ip;
    std::unique_ptr<pavo_driver> driver;

    LidarContext(int id, const std::string& ip_addr)
        : lidar_id(id),
        ip(ip_addr),
        driver(std::make_unique<pavo_driver>())
    {
    }
};

bool load_config(const std::string& filename, ClusterConfig& cfg)
{
    std::ifstream ifs(filename);
    if (!ifs.is_open())
    {
        std::cerr << "Cannot open config file: " << filename << std::endl;
        return false;
    }

    nlohmann::json j;
    try
    {
        ifs >> j;
    }
    catch (const std::exception& e)
    {
        std::cerr << "JSON parse error: " << e.what() << std::endl;
        return false;
    }

    try
    {
        cfg.lidar1_ip = j.at("lidar1_ip").get<std::string>();
        cfg.lidar2_ip = j.at("lidar2_ip").get<std::string>();
        cfg.unity_port = j.at("unity_port").get<int>();
        cfg.distance_min_cm = j.at("distance_min_cm").get<double>();
        cfg.distance_max_cm = j.at("distance_max_cm").get<double>();

        const auto& c = j.at("cluster");
        cfg.distance_diff_cm = c.at("distance_diff_cm").get<double>();
        cfg.angle_diff_deg = c.at("angle_diff_deg").get<double>();
    }
    catch (const std::exception& e)
    {
        std::cerr << "Missing or invalid field: " << e.what() << std::endl;
        return false;
    }

    return true;
}


std::vector<ClusterXY> cluster_by_angle_distance(
    const std::vector<pavo_response_scan_t>& scan, int angle_min, int dist)
{
    //const int ANGLE_TH = 500;     // 5 degree = 500 * 0.01 deg
    //const int DIST_TH = 5;       // 1 cm = 5 * 0.002 m

    std::vector<Cluster> clusters;
    std::vector<ClusterXY> clustersxy;
    Cluster current;

    int angle_start = 0;
    int dist_start = 0;

    for (size_t i = 0; i < scan.size(); i++)
    {
        const auto& p = scan[i];

        // bỏ point invalid
        if (p.distance == 0)
            continue;

        if (current.points.empty())
        {
            current.points.push_back(p);
            angle_start = p.angle;
            dist_start = p.distance;
            continue;
        }

        int angle_diff = std::abs(p.angle - angle_start);
        int dist_diff = std::abs(p.distance - dist_start);

        if (angle_diff <= angle_min && dist_diff <= dist)
        {
            current.points.push_back(p);
        }
        else
        {
            // kết thúc cụm cũ
            if (current.points.size() >= 3)   // bỏ cụm quá nhỏ
                clusters.push_back(current);

            current.points.clear();

            // bắt đầu cụm mới
            current.points.push_back(p);
            angle_start = p.angle;
            dist_start = p.distance;
        }
    }

    // đẩy cụm cuối
    if (current.points.size() >= 3)
        clusters.push_back(current);

	// chuyển sang tọa độ XY
    SinuLookupTable* sinu_ptr = SinuLookupTable::Instance();
    for (const auto& it : clusters)
    {
        ClusterXY temp;
        for (const auto& p : it.points)
        {
            pavo_response_pcd_t pcd;
            pcd.x = sinu_ptr->CosValue(p.angle) * p.distance;
            pcd.y = sinu_ptr->SinValue(p.angle) * p.distance;
            pcd.z = 0.0;
            pcd.intensity = p.intensity;
            temp.points.push_back(pcd);
		}
		clustersxy.push_back(temp);
    }

    return clustersxy;
}

std::vector<pavo_response_scan_t>
filterLidarPoints(const std::vector<pavo_response_scan_t>& input, double min, double max)
{
    std::vector<pavo_response_scan_t> output;
    output.reserve(input.size());

    for (const auto& p : input)
    {
        // 1. Bỏ điểm (0,0)
        if (p.distance == 0.0f)
            continue;

        // 2. Tính khoảng cách từ LiDAR tới điểm
        double dist = p.distance * 0.2f;

        // 3. Giữ điểm trong khoảng 20cm → 500cm
        if (dist >= min && dist <= max)
        {
            output.push_back(p);
        }
    }
    return output;
}

int send_pavo_point_udp(UdpSender& udp, double x_val, double y_val, uint8_t lidar_id)
{
    LidarPointPacket pkt;
    pkt.lidar_id = lidar_id;
    pkt.x = x_val;
    pkt.y = y_val;

    return sendto(udp.sock,
        (const char*)&pkt,
        sizeof(pkt),
        0,
        (sockaddr*)&udp.remote,
        sizeof(udp.remote));
}

int main()
{
    char buffer[MAX_PATH];
    GetCurrentDirectoryA(MAX_PATH, buffer);
    std::cout << "Current dir: " << buffer << std::endl;

    try{
        ClusterConfig cfg;

        if (!load_config("config.json", cfg))
        {
            return -1;
        }
        std::cout << "Unity port: " << cfg.unity_port << "\n";
        std::cout << "Lidar1 IP: " << cfg.lidar1_ip << "\n";
        std::cout << "Lidar2 IP: " << cfg.lidar2_ip << "\n";
        std::cout << "Min dist: " << cfg.distance_min_cm << " cm\n";
        std::cout << "Max dist: " << cfg.distance_max_cm << " cm\n";
        std::cout << "Cluster dist diff: " << cfg.distance_diff_cm << " cm\n";
        std::cout << "Cluster angle diff: " << cfg.angle_diff_deg << " deg\n";
        std::cout << "Pavo Lidar SDK test (UDP simulation)" << std::endl;
        
        UdpSender udp;
        if (!init_udp_sender(udp,
            "127.0.0.1", // Unity
            33333,        // port nhận
            40000))       // port gửi
        {
            return -1;
        }

		std::cout << "UDP sender initialized." << std::endl;

        std::vector<std::unique_ptr<LidarContext>> lidars;

        lidars.push_back(std::make_unique<LidarContext>(1, cfg.lidar1_ip));
        lidars.push_back(std::make_unique<LidarContext>(2, cfg.lidar2_ip));

        for (auto& lidar : lidars)
        {
            if (!lidar->driver->pavo_open(lidar->ip.c_str(), 2368))
            {
                std::cerr << "Failed to open Pavo Lidar "
                    << lidar->lidar_id << " (" << lidar->ip << ")\n";
                return -1;
            }
        }

        while (true)
        {
            for (auto& lidar : lidars) 
            {
                std::vector<pavo_response_scan_t> scan;
                std::vector<pavo_response_scan_t> filteredScan;
                if (lidar->driver->get_scanned_data(scan, 1000))
                {
                    filteredScan = filterLidarPoints(scan, cfg.distance_min_cm, cfg.distance_max_cm);

                    auto clusters = cluster_by_angle_distance(filteredScan, cfg.angle_diff_deg * 100, cfg.distance_diff_cm * 500);

                    for (size_t i = 0; i < clusters.size(); i++)
                    {
                        const auto& cluster = clusters[i].points;

                        size_t mid = cluster.size() / 2;
                        const auto& p = cluster[mid];

                        double x_val = p.x * 0.2;
                        double y_val = p.y * 0.2;

                        int status = send_pavo_point_udp(udp, x_val, y_val, lidar->lidar_id);
                        //std::cout << "Lidar " << lidar->lidar_id
                        //    << " Cluster " << i
                        //    << "status:" << status
                        //    << ": (" << x_val << ", " << y_val << ")\n";
                    }
                }
            }
        }
    }
    catch (const pavo_exception& e)
    {
        std::cerr << "Pavo exception: " << e.what() << std::endl;
    }
    
    return 0;
}

