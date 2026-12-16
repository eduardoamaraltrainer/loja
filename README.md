# Loja Moongy

Loja online em **Blazor (.NET 10)** com um microserviço de catálogo/encomendas sobre **PostgreSQL**,
com pipeline **GitHub Actions** → **SonarQube/SonarCloud** → **Docker (GHCR)** → **Kubernetes**, com aprovação manual para produção.

```
┌──────────────┐  HTTP/JSON  ┌────────────────────┐   EF Core   ┌────────────┐
│  Loja.Web    │ ──────────▶ │  Loja.Catalog.Api  │ ──────────▶ │ PostgreSQL │
│ Blazor Server│             │  Minimal API       │  (Npgsql)   │            │
└──────────────┘             └────────────────────┘             └────────────┘
```

## Estrutura

| Pasta | Conteúdo |
|---|---|
| `src/Loja.Web` | Front-end Blazor (catálogo, pesquisa, carrinho, checkout, gestão de produtos) |
| `src/Loja.Catalog.Api` | Microserviço: `/api/products` (CRUD + pesquisa), `/api/orders` (com controlo de stock), `/health/live`, `/health/ready` |
| `tests/Loja.Catalog.Api.Tests` | Testes unitários dos serviços + integração (`WebApplicationFactory`; PostgreSQL real na pipeline) |
| `tests/Loja.Web.Tests` | Testes do carrinho e de componentes (bUnit) |
| `k8s/` | Kustomize: `base` + overlays `staging` e `production` (HPA, PDB) |
| `.github/workflows` | `ci-cd.yml` (pipeline) e `deploy.yml` (deploy reutilizável) |
| `scripts/setup-github.ps1` | Cria environments com aprovações e proteção do branch `main` |

## Executar localmente

Com Docker:

```powershell
docker compose up --build
```

Loja em http://localhost:8080, API em http://localhost:8081/api/products.

Sem Docker (precisa de um PostgreSQL em `localhost:5432`, user/password `loja`):

```powershell
dotnet run --project src/Loja.Catalog.Api   # http://localhost:5100
dotnet run --project src/Loja.Web           # http://localhost:5215
```

A API aplica as migrações EF Core e cria dados de exemplo no arranque (`Database:InitializeOnStartup`).

### Testes

```powershell
dotnet test Loja.slnx --settings coverlet.runsettings --collect "XPlat Code Coverage"
```

Os testes de integração usam EF InMemory; se `TEST_POSTGRES_CONNECTION` estiver definida usam PostgreSQL real (é o que a pipeline faz).

### Nova migração

```powershell
dotnet tool restore
dotnet ef migrations add <Nome> -p src/Loja.Catalog.Api -o Data/Migrations
```

## Pipeline

```
PR / push main
  ├─ build-test     build · testes (unit + bUnit + integração c/ Postgres) · cobertura · Sonar Quality Gate
  ├─ k8s-validate   kustomize build + kubeconform (staging e production)
  └─ docker         build das 2 imagens (push para GHCR só em main) · SBOM + provenance
        │  (apenas push em main)
        ▼
     deploy-staging      automático
        ▼
     deploy-production   ⏸ aguarda aprovação dos revisores do environment "production"
```

Em PRs corre tudo até ao build das imagens, sem push nem deploy.

### Onde é feito o deploy

| Situação | Cluster |
|---|---|
| Environment **sem** o secret `KUBE_CONFIG` (por omissão) | Cluster **kind** criado no próprio runner do GitHub Actions. As imagens são carregadas do GHCR, o PostgreSQL recebe uma password aleatória e o smoke test valida a loja e a API via `port-forward`. O cluster é **efémero**: é destruído no fim do job, por isso serve para validar o deploy, não para servir utilizadores. |
| Environment **com** `KUBE_CONFIG` | Cluster real. Faz `kubectl apply`, espera pelo rollout, smoke test em `APP_URL` (se definida) e rollback automático se falhar. |

Staging e produção podem usar modos diferentes (ex.: staging em kind, produção num cluster real).

## Configuração no GitHub

### 1. Aprovações (environments + proteção do branch)

```powershell
./scripts/setup-github.ps1 -Repo <owner>/<repo> -Reviewers <user1>,<user2>
```

Cria:
- **staging**: só aceita deploys a partir de branches protegidos (`main`).
- **production**: **revisores obrigatórios**; o job fica em espera até alguém aprovar em *Actions → Review deployments*.
- **main protegido**: PR com pelo menos 1 aprovação, reviews antigas descartadas a cada novo push, conversas resolvidas e checks obrigatórios.

(Também pode ser feito à mão em *Settings → Environments* e *Settings → Branches*.)

### 2. Secrets e variables

| Nome | Tipo | Onde | Descrição |
|---|---|---|---|
| `SONAR_TOKEN` | secret | repositório | Token SonarCloud/SonarQube. Sem ele o passo Sonar é ignorado |
| `SONAR_PROJECT_KEY` | variable | repositório | Chave do projeto no Sonar |
| `SONAR_ORGANIZATION` | variable | repositório | Organização (só SonarCloud) |
| `SONAR_HOST_URL` | variable | repositório | Opcional, para SonarQube self-hosted (por omissão `https://sonarcloud.io`) |
| `KUBE_CONFIG` | secret | cada environment | Opcional: kubeconfig de um cluster real em **base64** (sem ele usa kind no runner) (`[Convert]::ToBase64String([IO.File]::ReadAllBytes("kubeconfig"))`) |
| `POSTGRES_PASSWORD` | secret | cada environment | Password do PostgreSQL (obrigatória com cluster real; em kind é gerada) |
| `REGISTRY_PULL_TOKEN` | secret | cada environment | Opcional: PAT com `read:packages` se as imagens GHCR forem privadas |
| `APP_HOST` | variable | cada environment | Host do Ingress (ex.: `staging.loja.exemplo.pt`) |
| `APP_URL` | variable | cada environment | URL pública, usada no smoke test e no link do deploy |

No SonarCloud, desative *Automatic Analysis* (a análise é feita pela pipeline) e configure o Quality Gate: a pipeline falha se não passar.

### 3. Requisitos de um cluster real

- Ingress controller **ingress-nginx** (as anotações de sticky session são necessárias para Blazor Server com várias réplicas).
- StorageClass por omissão (PVC do PostgreSQL).
- metrics-server (HPA em produção).

> Em produção recomenda-se uma base de dados gerida (Azure Database for PostgreSQL, RDS, Cloud SQL…).
> Basta remover `postgres.yaml` do overlay e apontar `ConnectionStrings__CatalogDb` para o servidor gerido.
