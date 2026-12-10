# Deploy do piloto — VPS único (Brasil)

Sobe o stack completo (**Postgres + API .NET 8 + Caddy**) em **uma máquina só**, com **HTTPS automático** e o frontend servido na **mesma origem** da API (sem CORS). É o Épico A do [PRD do piloto](../03-PRD-Piloto-e-Deploy.md) (issue #16).

```
Internet ──HTTPS──▶ Caddy (web) ──┬─ /api/*  ──▶ API .NET (api:8080)
                    :80 :443       └─ demais  ──▶ SPA estático (/srv)
                                                     API ──▶ Postgres (db:5432)
                                                     API ──▶ /data/uploads (fotos)
```

Só o container **web** expõe portas ao host. API e banco ficam na rede interna do compose.

## Pré-requisitos

- Um **VPS em região Brasil** (LGPD + latência). Para o stack do piloto, mire **2 GB de RAM** (Postgres + .NET + Caddy juntos não cabem bem em 1 GB). Ex.: Vultr/DigitalOcean/Hetzner cobram por hora — dá para subir para a demo e destruir depois.
- **Docker** + **Docker Compose v2** instalados no VPS.
- Um **domínio (ou subdomínio)** com um registro **A** apontando para o **IP do VPS** — necessário para o Let's Encrypt emitir o certificado.

Instalar Docker num Ubuntu zerado:

```bash
curl -fsSL https://get.docker.com | sh
```

## Passo a passo

```bash
# 1. Clonar o repositório no VPS
git clone <url-do-repo> crm && cd crm/deploy

# 2. Criar o .env a partir do exemplo e editar os segredos
cp .env.example .env
nano .env          # DOMAIN, TLS_EMAIL, senhas, JWT_KEY, admin inicial

# 3. Gerar uma JWT_KEY forte de verdade (cole no .env)
openssl rand -base64 48

# 4. Apontar o DNS: registro A do DOMAIN -> IP do VPS (fazer antes de subir)

# 5. Subir o stack (build + start em background)
docker compose -f docker-compose.prod.yml up -d --build

# 6. Acompanhar os logs (migrations + seed rodam no start da API)
docker compose -f docker-compose.prod.yml logs -f api
```

Na primeira subida o Caddy emite o certificado TLS automaticamente (pode levar alguns segundos). Depois é só abrir `https://<DOMAIN>` no celular.

## Variáveis (`.env`)

| Variável | Para quê |
|----------|----------|
| `DOMAIN` | Domínio público. `localhost` p/ testar sem domínio (cert interno). |
| `TLS_EMAIL` | E-mail do Let's Encrypt. |
| `POSTGRES_USER` / `POSTGRES_PASSWORD` / `POSTGRES_DB` | Credenciais do banco. |
| `JWT_KEY` | **Trocar** o placeholder — ≥ 32 bytes, aleatória. |
| `ADMIN_EMAIL` / `ADMIN_SENHA` / `ADMIN_NOME` | Admin inicial (seed roda **uma vez**). |
| `CLINICA_NOME` | Nome da clínica no seed. |
| `SEED_PROCEDIMENTOS` | `true` para popular procedimentos de exemplo. |
| `LIMITE_PROFISSIONAIS` | Vagas de profissional do plano contratado. Só é lido no primeiro start; para mudar depois, `UPDATE "Clinicas" SET "LimiteProfissionais" = <novo_valor>;` direto no Postgres do cliente. |
| `SUPERADMIN_EMAIL` / `SUPERADMIN_SENHA` / `SUPERADMIN_NOME` | **Sua** conta de suporte, acima do Admin da clínica — só ela gerencia contas Profissional e redefine senha de terceiros. Só é criada se `SUPERADMIN_SENHA` estiver preenchida (mesma regra "roda uma vez" do Admin). Sem ela, ninguém consegue liberar vaga de profissional depois. |

Segredos ficam **só no `.env`** do VPS (não versionado). O `appsettings.json` mantém apenas placeholders de desenvolvimento.

## Persistência

Os dados sobrevivem a `docker compose down` / recriação de containers porque ficam em **volumes nomeados**:

- `crm_pgdata` → banco (Postgres).
- `crm_uploads` → **fotos/arquivos** (`/data/uploads`). Nunca no Postgres, nunca no PC do cliente.
- `caddy_data` → certificados TLS (evita re-emitir a cada restart).

> `docker compose down` **preserva** os volumes. `docker compose down -v` **apaga** os dados — não use em produção.

## Trocar o domínio

1. Ajuste o registro **A** do novo domínio para o IP do VPS.
2. Edite `DOMAIN` (e `TLS_EMAIL`) no `.env`.
3. `docker compose -f docker-compose.prod.yml up -d` (recria só o web; o Caddy reemite o certificado).

## Operação do dia a dia

```bash
# Status / logs
docker compose -f docker-compose.prod.yml ps
docker compose -f docker-compose.prod.yml logs -f api

# Atualizar após um git pull
# (com a demo ligada via COMPOSE_FILE no .env, use só `docker compose up -d --build`, sem -f)
git pull && docker compose -f docker-compose.prod.yml up -d --build

# Parar (mantém os dados)
docker compose -f docker-compose.prod.yml down
```

## Demo gratuita (sem domínio, sem VPS)

Para colocar a **demonstração** no ar sem pagar nada e sem comprar domínio, use uma imagem única (API + site no mesmo container, `deploy/Dockerfile.single`) em dois serviços gratuitos:

- **[Render](https://render.com)** roda o container no plano free e dá um endereço `https://<nome>.onrender.com` com HTTPS.
- **[Neon](https://neon.tech)** fornece o Postgres gratuito. O plano free não expira e não pede cartão. O Postgres gratuito do próprio Render é apagado depois de 30 dias, por isso não é usado aqui.

### Passo a passo (cerca de 15 minutos, tudo pelo navegador)

1. **Neon**: crie uma conta e um projeto (região *AWS US East* fica perto do Render) e copie a **connection string**. Ela tem o formato `postgresql://usuario:senha@ep-xxxx.neon.tech/neondb?sslmode=require`. Pode colar nesse formato mesmo: a API converte sozinha.
2. **Render**: crie uma conta entrando com o GitHub e clique em **New → Blueprint**. Escolha este repositório e o branch. O Render lê o `render.yaml` da raiz.
3. Quando ele pedir `ConnectionStrings__DefaultConnection`, cole a connection string do Neon. A `Jwt__Key` é gerada sozinha.
4. **Apply**. O primeiro build leva de 5 a 10 minutos. No fim aparece o endereço `https://crm-clinica-demo.onrender.com` (ou com um sufixo, se o nome já estiver em uso).
5. Coloque esse endereço no topo do `README.md` (seção "Demonstração ao vivo").

### Como se comporta no plano gratuito

- **Dorme depois de 15 minutos sem acesso.** O primeiro acesso depois disso leva cerca de 1 minuto. **Abra a demo uns 2 minutos antes de apresentar.**
- Cada vez que acorda ou reinicia, ela **recria pacientes, triagem e agenda** (`Seed__DemoRecriarAoIniciar`), então "hoje" na agenda é sempre hoje. Clínica, usuários e catálogo são mantidos, e quem já estava logado continua logado.
- O disco é temporário: fotos enviadas durante a apresentação somem no próximo reinício. Para uma demo, tudo bem.
- Cada `git push` no branch configurado gera um deploy novo (`autoDeploy`).

> Isso é **só para demonstração**. A clínica real continua no VPS (`docker-compose.prod.yml`): dados de saúde precisam de disco persistente, backup e servidor no Brasil.

## Ambiente de demonstração (apresentar ao vivo sem dado real)

Uma **segunda cópia do sistema**, com **dados 100% fictícios**, no mesmo VPS e em outro subdomínio (ex.: `demo.suaclinica.com.br`). Serve para apresentar a clientes e investidores e para testar uma feature em tela antes da produção ([issue #24](https://github.com/Nathan-Rodrigues-Dev-hub/crm-clinica-estetica/issues/24)). **Nada da produção aparece nela.** Banco, uploads e chave JWT são separados, então um login da demo não vale na produção.

```
Caddy (443) ──┬─ DOMAIN       ──▶ api      ──▶ db        (produção, dados reais)
              └─ DEMO_DOMAIN  ──▶ api-demo ──▶ db-demo   (demo, dados fictícios)
```

O banco da demo nasce populado (`Seed__Demo=true`, ver `backend/src/Crm.Api/Common/DemoSeeder.cs`):

- 17 pacientes;
- 4 solicitações pendentes na **triagem**, mais 1 recusada por contraindicação (gestante);
- **agenda** da semana: atendimentos de hoje, dos próximos dias e dos dias anteriores (realizado, faltou, cancelado);
- 2 profissionais e o catálogo de procedimentos.

Nessa tela de login aparecem botões de **entrar com um clique** como Admin, Recepção ou Profissional (todos com a senha `Admin@123`). No app aparece uma faixa avisando que o ambiente é de demonstração.

### Ligar a demo

1. Crie um registro **A** `demo.<seu-domínio>` apontando para o IP do VPS.
2. No `.env` do VPS, descomente e preencha o bloco **Ambiente de DEMONSTRAÇÃO** (veja o `.env.example`):
   ```bash
   COMPOSE_FILE=docker-compose.prod.yml:docker-compose.demo.yml
   DEMO_DOMAIN=demo.suaclinica.com.br
   DEMO_POSTGRES_PASSWORD=<outra senha>
   DEMO_JWT_KEY=<openssl rand -base64 48, diferente da JWT_KEY>
   ```
3. Suba:
   ```bash
   docker compose up -d --build
   ```

> **Com a demo ligada, rode `docker compose ...` sem `-f`.** O `COMPOSE_FILE` do `.env` já inclui os dois arquivos. Se você passar `-f docker-compose.prod.yml` sozinho, o `.env` é ignorado: o Caddy é recriado sem o site da demo e ela sai do ar (a produção não é afetada).

### Antes de cada apresentação: recriar a demo

As datas da agenda são calculadas a partir do dia em que o banco é criado. Rode o reset pouco antes de apresentar, para que "hoje" na agenda seja hoje de fato. O reset também apaga o que o público tiver preenchido na apresentação anterior:

```bash
./demo-reset.sh
```

O script só remove `api-demo`, `db-demo` e os volumes da demo. A produção continua no ar.

### Memória

A demo acrescenta um Postgres enxuto e uma segunda API .NET, cerca de 300 a 400 MB. Num VPS de 2 GB cabe, mas fica no limite. Se a produção ficar lenta, desligue a demo entre apresentações:

```bash
docker compose stop api-demo db-demo
```

## Aceite (checklist do PRD)

- [ ] `https://<DOMAIN>` abre no celular, com cadeado (HTTPS válido).
- [ ] Login funciona; navegação sem `localhost` em nenhuma chamada.
- [ ] Enviar uma anamnese pelo link público conclui com sucesso.
- [ ] Após `docker compose down` e `up`, pacientes/anamneses/agenda **e fotos** continuam lá.

> Os dados persistem em volumes nomeados do Docker (`crm_pgdata`, `crm_uploads`). Backup automático offsite está **fora do escopo** do piloto (decisão do dono do projeto).
