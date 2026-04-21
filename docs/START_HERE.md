# DEA Planning Studio Documentation

This is the central hub for all technical, clinical, and development documentation for the DEA Planning Studio. Please select the guide that best fits your role.

---

## Researcher's Portal
*Focus: MATLAB Logic, Biomechanical Modeling, and Compilation.*
- **[MATLAB Integration & Compilation](./technical/matlab_integration.md)**: Procedures for modifying MATLAB code and bridging to C++.
- **[Architectural Design Overview](./technical/design_overview.md)**: Technical deep-dive into the multi-layer (MATLAB/C++/C#) architecture.

## Clinician's Portal
*Focus: Patient Management and Surgical Planning.*
- **[Application User Manual](./tutorial/user_manual.md)**: Step-by-step guide for clinical users.
- **[Environment Setup & First Build](./tutorial/setup_and_build.md)**: Guide for setting up a clinical workstation.

## Developer's Portal
*Focus: UI Development, Native Bridges, and System Engineering.*
- **[UI & Pipeline Development](./developer/ui_and_pipeline.md)**: Guidance on extending the MAUI interface and workflow.
- **[Workflow Reference](./developer/workflow_reference.md)**: Technical breakdown of the development cycle.

---

### Project Structure Overview
- `Original code/`: Source MATLAB logic and research scripts.
- `source/`: Production codebase (C++, .NET MAUI).
- `docs/`: All documentation (Technical, Tutorial, Developer).
- `env/`: Project-specific environment configuration.
