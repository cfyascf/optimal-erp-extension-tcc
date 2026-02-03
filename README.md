# ⚡ Event-Driven ERP Extension Hub

![Build Status](https://img.shields.io/badge/build-passing-brightgreen)
![Architecture](https://img.shields.io/badge/architecture-event--driven-orange)
![License](https://img.shields.io/badge/license-MIT-blue)

> **A High-Performance Architecture Proof of Concept (PoC) for mitigating ERP latency using CQRS, Kafka, and GraphQL.**

---

## 📖 The Problem
In enterprise scenarios, extending functionality from legacy ERPs (like **SAP S/4HANA**) often leads to performance bottlenecks. Direct synchronous calls via OData often suffer from:
* **High Latency:** Users wait seconds (or minutes) for data to load.
* **Timeouts:** Large datasets cause the request to fail entirely.
* **Data Mismatches:** Synchronization issues between satellite systems and the core ERP.

## 🚀 The Solution
This project implements a **CQRS (Command Query Responsibility Segregation)** pattern to decouple the "Read" operations from the ERP. Instead of querying SAP directly, the frontend consumes data from a highly optimized Read-Model, populated asynchronously via an Event-Driven pipeline.

### Architecture Overview

```mermaid
graph LR
    subgraph Legacy Layer ["🐢 Slow Zone"]
        SAP[Fake SAP API] 
    end

    subgraph Ingestion ["⚙️ Processing Zone"]
        Worker[Ingestion Worker]
        Kafka{Apache Kafka}
    end

    subgraph Read Layer ["⚡ Fast Zone"]
        Consumer[Sync Service]
        DB[(SQL Read-Model)]
        GQL[GraphQL API]
    end

    subgraph Presentation ["💻 User Interface"]
        UI[SAP Fiori UI5]
    end

    SAP -- "High Latency (JSON)" --> Worker
    Worker -- "Events" --> Kafka
    Kafka -- "Stream" --> Consumer
    Consumer -- "Upsert" --> DB
    UI -- "Fast Query" --> GQL
    GQL -- "Select" --> DB
