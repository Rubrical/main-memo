# Main Memo

Servidor MCP de memória compartilhada entre agentes. Especificação em `ESPECIFICACAO.md`, divergências em `docs/divergencias.md`.

## Desenvolvimento

Precisa de .NET 10, Node 22.22+ e Podman.

```bash
scripts/db.sh start                          # Postgres 18 em 127.0.0.1:54329
dotnet run --project src/MainMemo.Api        # API e agendador em http://localhost:5080
cd src/main-memo-web && npm ci && npm run dev   # painel em http://localhost:5173
dotnet test MainMemo.slnx                    # testes (usam um banco temporário)
scripts/metrics.sh                           # CPU, RAM e disco
```

Em desenvolvimento o usuário é `eu@localhost` e o painel não pede login. O e-mail usa os user-secrets `EMAIL_*`; para os lembretes chegarem, rode com `BOOTSTRAP_EMAIL=seu@email`.

## Criar um cliente e conectar

```bash
dotnet run --project src/MainMemo.Api -- client create --name "Claude Code - notebook"
# reinicie a API, ou crie pelo painel em /clientes, que vale na hora
claude mcp add --transport http main-memo http://localhost:5080/mcp --header "Authorization: Bearer mm_..."
```

opencode (`opencode.json`):

```json
{ "mcp": { "main-memo": { "type": "remote", "url": "http://localhost:5080/mcp", "headers": { "Authorization": "Bearer {env:MAIN_MEMO_TOKEN}" } } } }
```

Clientes web (Gemini, Claude web) usam um token com `--transport url` na forma `https://MCP_HOST/mcp/mm_...`, e precisam que o servidor esteja acessível pela internet com HTTPS.

As instruções para os agentes estão em `skills/main-memo/SKILL.md`, `AGENTS.md` e `CLAUDE.md`.

## Rodar com containers

```bash
cp deploy/.env.example deploy/.env           # preencha
(cd src/main-memo-web && npm ci && npm run build) && mkdir -p deploy/web && cp -r src/main-memo-web/dist/. deploy/web/
cd deploy && podman compose -f compose.yaml -f compose.local.yaml up -d --build   # com Postgres local
# em produção (Neon): docker compose up -d --build
```

Painel em `http://painel.localhost:8080`, MCP em `http://mcp.localhost:8080/mcp`. O primeiro cliente: `podman compose exec api dotnet MainMemo.Api.dll client create --name X`, seguido de `podman compose restart api`.

Com `compose.local.yaml` o banco é local e o `DATABASE_URL` do `.env` é ignorado. Em produção, preencha com a URL do Neon. Nos comandos `exec` e `restart` abaixo, repita os mesmos `-f`.

## Backup

`deploy/backup.sh` gera um dump cifrado por dia e guarda 7 dias. Defina `BACKUP_PASSPHRASE`.

## O que ainda depende de você

- [ ] Neon: criar o banco, pôr a URL no `.env` e conferir no console se suspende (OP-05).
- [ ] Exposição pública: domínio, TLS e Cloudflare Access (`ACCESS_TEAM_DOMAIN`, `ACCESS_AUD`). Sem isso o painel só abre em `Development`.
- [ ] Deploy na VM e publicação da imagem.
- [ ] Rodar o CI no GitHub.
- [ ] UC-01 e UC-02 com Gemini, Claude Code e opencode de verdade.
- [ ] Depois de conferir o e-mail, considere trocar a senha de app: ela passou por um chat.
