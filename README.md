# Main Memo

Servidor MCP de memória compartilhada entre agentes. Especificação em `ESPECIFICACAO.md`,
divergências em `docs/divergencias.md`.

## Rodar backend e frontend juntos

Precisa de .NET 10, Node 22.22+ e Podman.

```bash
scripts/dev.sh
```

O script sobe o Postgres local, a API em `http://localhost:5080` e o painel em `http://localhost:5173`.
O painel encaminha `/api` para a API. Ctrl+C encerra a API e o painel.

**Primeiro acesso:** o administrador é `eu@localhost.dev`. Em desenvolvimento nenhum e-mail é enviado; o link
para criar a senha aparece no log da API (procure por `aceitar-convite`). Se perdeu o link:

```bash
dotnet run --project src/MainMemo.Api -- user link --email eu@localhost.dev
```

Se preferir dois terminais:

```bash
scripts/db.sh start && dotnet run --project src/MainMemo.Api    # terminal 1
cd src/main-memo-web && npm ci && npm run dev                   # terminal 2
```

Testes (usam um banco temporário no Postgres local): `dotnet test MainMemo.slnx`.
Métricas de CPU, RAM e disco: `scripts/metrics.sh`.

## Usuários e permissões

- Só se entra por convite. O administrador convida em **Usuários**; o convite vale 7 dias.
- **Administrador do sistema:** convida, desativa e promove usuários. Não enxerga memórias de ninguém.
- **Equipes:** workspaces compartilhados, com papéis *admin* e *membro*. Membro lê e escreve; lixeira, estrutura
  e convites são do admin.
- **Agentes:** cada um usa um token com permissões próprias (`memory:read`, `memory:write`, `memory:delete`, `jobs`).

## Implantar com nginx em contêiner (imagens do ghcr)

O CI publica `main-memo-api` e `main-memo-web` no ghcr a cada push na `main`. No servidor bastam
`deploy/compose.server.yaml` e um `.env` (modelo em `deploy/.env.server.example`); os blocos do nginx estão em
`deploy/nginx-container.conf`.

```bash
docker compose -f compose.server.yaml pull && docker compose -f compose.server.yaml up -d   # instalar e atualizar
```

## Implantar com nginx instalado no sistema

O nginx do servidor faz o HTTPS e entrega o painel. A API roda em um contêiner preso em `127.0.0.1`.
Precisa de Docker (ou Podman), do plugin Compose e do certbot.

1. Aponte o DNS do domínio para o servidor e clone o repositório nele.
2. `cp deploy/.env.example deploy/.env && chmod 600 deploy/.env` e preencha `DATABASE_URL`, `PUBLIC_URL`,
   `BOOTSTRAP_EMAIL`, `EMAIL_*` e `BACKUP_PASSPHRASE`.
3. Painel: `deploy/publish-web.sh` (gera em contêiner e copia para `/var/www/main-memo`).
4. API: `cd deploy && docker compose up -d --build`. As tabelas são criadas na subida.
5. Certificado: `sudo certbot certonly --nginx -d SEU.DOMINIO`.
6. nginx: copie `deploy/nginx.conf` para `/etc/nginx/conf.d/main-memo.conf`, troque `memo.exemplo.com` pelo
   seu domínio e rode `sudo nginx -t && sudo systemctl reload nginx`.
   Em Fedora, RHEL e derivados: `sudo setsebool -P httpd_can_network_connect 1`.
7. Abra o e-mail de convite e crie sua senha. Se não chegar:
   `docker compose exec api dotnet MainMemo.Api.dll user link --email SEU@EMAIL`.

Para atualizar: `git pull`, repita os passos 3 e 4.

## Conectar um agente

Crie o cliente no painel em **Clientes** (vale na hora). O token aparece uma única vez.

```bash
claude mcp add --transport http main-memo https://SEU.DOMINIO/mcp --header "Authorization: Bearer mm_..."
```

opencode (`opencode.json`):

```json
{
  "mcp": {
    "main-memo": {
      "type": "remote",
      "url": "https://SEU.DOMINIO/mcp",
      "headers": { "Authorization": "Bearer {env:MAIN_MEMO_TOKEN}" }
    }
  }
}
```

Clientes web (Gemini, Claude web) usam um token "na URL": `https://SEU.DOMINIO/mcp/mm_...`.
As instruções para os agentes estão em `skills/main-memo/SKILL.md`, `AGENTS.md` e `CLAUDE.md`.

## Backup

`deploy/backup.sh` gera um dump cifrado e guarda 7 dias. No cron:
`2 3 * * * /caminho/main-memo/deploy/backup.sh`. O banco guarda também as chaves que assinam as sessões:
trate o backup e o acesso ao banco como segredos.

## O que ainda depende de você

- [ ] Fazer o deploy no servidor.
- [ ] Rodar o CI no GitHub.
- [ ] UC-01 e UC-02 com Gemini, Claude Code e opencode de verdade.
- [ ] Trocar a senha de app do Gmail: ela passou por um chat.
