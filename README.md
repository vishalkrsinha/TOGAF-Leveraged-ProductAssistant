
---

# Product Assistant – TOGAF Leveraged Implementation

## Overview

This project implements a **Product Assistant** solution designed around the **TOGAF framework principles** (https://www.opengroup.org/togaf), ensuring that business, data, application, and technology architecture concerns are clearly addressed.

* **Business Architecture**: Users query product attributes (e.g., bearing dimensions, performance).
* **Data Architecture**: Product data is modeled in structured JSON documents.
* **Application Architecture**: Azure Functions orchestrate query parsing, data lookup, caching, and security.
* **Technology Architecture**: Azure OpenAI, Redis, and Azure Functions are leveraged with feature-flag based runtime toggling.

The solution demonstrates modularity, scalability, and testability, aligning with TOGAF’s **ADM phases** — particularly **Phase G (Implementation Governance)** and **Phase H (Architecture Change Management)**, by enabling feature toggles (OpenAI, Redis, Security) dynamically without redeployment.

![alt text](image.png)
---

## Features

* **Natural Language Query Parsing**: Uses Azure OpenAI to identify product & attribute from queries.
* **Fallback to Data Layer**: Queries fetch product data from JSON files (and later Redis integration).
* **Feature Flags**: Runtime toggling of features (OpenAI, Redis, Security) via API.
* **Caching**: Redis integration for performance (with HIT/MISS indicators).
* **Security (Pluggable)**: API Key checks and rate limiting (configurable).

---

## Architecture at a Glance

* **Azure Functions**

  * `ProductAssistantFunction` → Handles product queries.
  * `FeatureFlagsFunction` → Manage runtime feature toggles.

* **Core Services**

  * `QueryHandler` → Orchestrates AI parsing, data lookup, caching.
  * `OpenAiService` → Connects to Azure OpenAI API.
  * `DataService` → Reads JSON product data.
  * `RedisCache` → Handles caching (if enabled).
  * `FeatureFlagService` → Manages feature states.
  * `SecurityService` → Manages Security states.

---

## Prerequisites

* [.NET 8 SDK](https://dotnet.microsoft.com/)
* [Docker](https://www.docker.com/) & Docker Compose
* Azure OpenAI credentials (endpoint, deployment, API key)
* (Optional) Redis instance

---

## 📂 Solution Structure

```
PhaseG-ImplementationGovernancePhase/
│
├── src/                     
│   ├── ProductAssistant.Core        # Interfaces (ICache, IOpenAI, IData, IQueryHandler, etc.)
│   ├── ProductAssistant.Services    # Services (RedisCache, OpenAiService, DataService, FeatureFlagService)
│   ├── ProductAssistant.Application # Query orchestration (QueryHandler)
│   └── ProductAssistant.Functions   # Azure Functions (ProductAssistantFunction, FeatureFlagsFunction)
│
├── docker-compose.yml               # Redis + Function runtime
├── ProductAssistant.sln             
└── README.md                        
```

👉 **To Run**: Use the **PhaseG-ImplementationGovernance** folder as the root.

---

## 🚀 Running the Solution

1. Clone the repo & navigate to the folder:

   ```bash
   cd PhaseG-ImplementationGovernance\infra
   ```
2. Start dependencies:

   ```bash
   docker-compose up --build
   ```
3. Once up, the Function App will be available at:

   ```
   http://localhost:7071
   ```

---

## 🔍 Available Endpoints

* **Ask a query**

  ```http
  POST /api/ProductAssistant
  {
      "Query": "What is the bore diameter of 6205?"
  }
  ```

  ✅ Returns answer from OpenAI (or DB fallback).
  ✅ If Redis is enabled → adds `[CACHE HIT]` or `[CACHE MISS]` in response body.

* **View feature flags**

  ```http
  GET /api/Flags
  ```

  Example:

  ```json
  { "redis": false, "security": false }
  ```

* **Toggle feature flags**

  ```http
  POST /api/Flags
  {      
      "redis": true,
      "security": true
  }
  ```

---

## 🛡️ Security Features

Security is modular and **toggled at runtime** via feature flags. Current implementation supports:

* **Function-level security**: if `security=true`, requests must provide an API key header:

  ```http
  x-api-key: super-secret-key
  ```
---

* **Rate Limiting**

Send the same query **more than 5 times within a minute** (per API key):

```http
POST http://localhost:7071/api/ProductAssistant
x-api-key: dev-api-key
...
```

➡️ Response after 5th request: **429 Too Many Requests**

This ensures your API protects against **abuse / DDoS-like flooding**.

---

### 🔑 Testing Security in Postman

1. Enable security:

   ```http
   POST /api/Flags
   { "security": true }
   ```
2. Call ProductAssistant **without header**:

   * Response → `401 Unauthorized (API key required)`
3. Call again **with header**:

   ```http
   x-api-key: super-secret-key
   ```

   * Response → Normal function answer.

---

## 📦 Redis Caching Behavior

When **redis=true**:

* First query → `[CACHE MISS] …`
* Same query again → `[CACHE HIT] …`
* If Redis is disabled → responses are clean (no cache prefix).

This allows testing of caching improvements seamlessly from Postman.

---

## ⚠️ Graceful Fallbacks

* If **OpenAI fails or is disabled** → Returns `OpenAI feature disabled via flags.`
* If **attribute not matched in DB** → Returns `I’m sorry, I can’t find that information.`
* If **query empty** → Returns `400 Bad Request (query cannot be empty)`

---

## ✅ How to Test

1. Run the stack (`docker-compose up`).
2. Toggle flags with `/api/Flags`.
3. Use Postman to test:

   * Product queries
   * Redis behavior (see HIT/MISS)
   * Security enforcement (API key headers).

---

💡 This challenge demonstrates **TOGAF-driven governance** applied to a **cloud-supported, modular solution** with runtime feature toggling.

---
