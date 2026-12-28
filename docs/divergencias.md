# Divergências da especificação

| Onde | O que mudou | Motivo |
|---|---|---|
| §2 Monorepo | Regras em `src/MainMemo.Core`, host em `src/MainMemo.Api` | Separar responsabilidades; MCP e painel usam os mesmos serviços |
| §2, §12 | Sem Cloudflare Tunnel. Caddy publica só em `127.0.0.1:8080` (diverge de OP-06) | Decisão do projeto |
| TK-08 | IP vem do `X-Forwarded-For` posto pelo Caddy, não de `CF-Connecting-IP` | Sem túnel, o cabeçalho da Cloudflare poderia ser forjado |
| §2 Testes | Postgres em contêiner Podman (`scripts/db.sh`), sem Testcontainers | Decisão do projeto |
| §12 E-mail | SMTP do Gmail (porta 587) | Decisão do projeto |
| TK-06 | A CLI `client create` roda em outro processo: reinicie a API (ou espere a hora cheia, quando o cache é recarregado) | A especificação não prevê como avisar o processo da API |
| §3 `.esproj` | SDK `1.0.7845509`; `TargetPlatform*` vazios removidos | MR-03 e MR-04: a solution compila sem eles |
| MR-01 a CI | `dotnet build MainMemo.slnx` não precisa de `npm install` (`ShouldRunNpmInstall=false`) | O build do painel é um passo separado |

## Interpretações

- TK-10 vale ao pé da letra: nos primeiros 10 minutos nada bloqueia, nem nome diferente.
- RN-09 vale também para nomes, títulos e descrições; a checagem de segredo (RN-15) também.
- Sem rota `/equipes` nem ferramentas de equipe (fase 5). As tabelas já existem.
