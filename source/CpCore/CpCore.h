#pragma once


#include "cp_stdafx.h"


// 1. Mesh Node: Represents a single STL object
struct MeshNode {
    int id;
    int parentSessionId;
    std::string name;       // "Femur", "Pelvis"
    std::string filePath;   // "C:/Data/patient1_femur.stl"
    std::array<float, 16> transform; // 4x4 Matrix
    bool isVisible;

    MeshNode() {
        // Identity Matrix
        transform = { 1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1 }; //Todo: if we use advanced linear manipulation we would replace this with glm matrices 
        isVisible = true;
    }
};

// 2. Session Node: Represents a timepoint (Pre-Op, Post-Op)
struct SessionNode {
    int id;
    int parentPatientId;
    std::string name; // "Pre-Op", "Planned"
    std::string workingFolder;
    std::string caseName;
    int laterality;
    int preOpOrPostOp;
    std::map<int, std::shared_ptr<MeshNode>> meshes;

    SessionNode() : id(0), parentPatientId(0), laterality(1), preOpOrPostOp(1) {}
};

// 3. Patient Node: The root entity
struct PatientNode {
    int id;
    std::string name;
    std::string mrn; // Medical Record Number
    std::map<int, std::shared_ptr<SessionNode>> sessions;
};
