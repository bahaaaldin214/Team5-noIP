#pragma once

#include "cp_stdafx.h"

#include "CpCore.h"

class DataManager {
private:
    std::map<int, std::shared_ptr<PatientNode>> patients;
    int nextId = 1;

    // Recursive mutex allows a thread to lock multiple times 
    // (e.g. CreateSession calls GetPatient) without deadlocking.
    mutable std::recursive_mutex _mutex;

public:
    static DataManager& Instance() {
        static DataManager instance;
        return instance;
    }

    int GenerateId() {
        std::lock_guard<std::recursive_mutex> lock(_mutex);
        return nextId++;
    }

    int CreatePatient(const std::string& name, const std::string& mrn) {
        std::lock_guard<std::recursive_mutex> lock(_mutex);
        auto p = std::make_shared<PatientNode>();
        p->id = nextId++;
        p->name = name;
        p->mrn = mrn;
        patients[p->id] = p;
        return p->id;
    }

    int CreateSession(int patientId, const std::string& name) {
        std::lock_guard<std::recursive_mutex> lock(_mutex);
        auto patient = GetPatient(patientId);
        if (!patient) return -1;

        auto s = std::make_shared<SessionNode>();
        s->id = nextId++;
        s->parentPatientId = patientId;
        s->name = name;
        patient->sessions[s->id] = s;
        return s->id;
    }

    int AddMesh(int sessionId, const std::string& name, const std::string& path) {
        std::lock_guard<std::recursive_mutex> lock(_mutex);
        auto session = GetSession(sessionId);
        if (!session) return -1;

        auto m = std::make_shared<MeshNode>();
        m->id = nextId++;
        m->parentSessionId = sessionId;
        m->name = name;
        m->filePath = path;
        session->meshes[m->id] = m;
        return m->id;
    }

    // Lookup Helpers
    std::shared_ptr<PatientNode> GetPatient(int id) {
        std::lock_guard<std::recursive_mutex> lock(_mutex);
        if (patients.find(id) != patients.end()) return patients[id];
        return nullptr;
    }

    std::shared_ptr<SessionNode> GetSession(int id) {
        std::lock_guard<std::recursive_mutex> lock(_mutex);
        for (auto& p : patients) {
            if (p.second->sessions.count(id)) return p.second->sessions[id];
        }
        return nullptr;
    }

    std::shared_ptr<MeshNode> GetMesh(int id) {
        std::lock_guard<std::recursive_mutex> lock(_mutex);
        for (auto& p : patients) {
            for (auto& s : p.second->sessions) {
                if (s.second->meshes.count(id)) return s.second->meshes[id];
            }
        }
        return nullptr;
    }
};