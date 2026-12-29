# Divergências da especificação

| Onde | O que mudou | Motivo |
|---|---|---|
| §2 Monorepo | Regras em `src/MainMemo.Core`, host em `src/MainMemo.Api` | Separar responsabilidades |
| §2, §12 | nginx do servidor no lugar de Caddy e Cloudflare Tunnel; um só domínio para painel e MCP | Decisão do projeto |
| §2, §12 | O Kestrel entrega o painel a partir de `wwwroot` | Uma imagem e um contêiner só |
| §9, PN-01 a PN-03 | Login próprio (ASP.NET Core Identity, cookie de sessão) no lugar do Cloudflare Access | Decisão do projeto |
| PN-04 | Sem sessão, a API responde 401 e o painel vai para `/entrar` | Consequência do login próprio |
| PN-08 | Não existe mais usuário fixo de desenvolvimento | O login funciona igual em qualquer ambiente |
| TK-08 | O IP vem do `X-Forwarded-For` posto pelo nginx | A API só escuta em `127.0.0.1` |
| TK-19 | No nginx, `/mcp/` fica sem access log e sem error log | O nginx não filtra o error log; o token apareceria |
| OP-06 | No servidor a API não publica porta (rede do nginx); o `compose.yaml` local publica em `127.0.0.1` | O nginx está em outro Compose |
| §2 Testes | Postgres em contêiner Podman (`scripts/db.sh`), sem Testcontainers | Decisão do projeto |
| §12 E-mail | SMTP do Gmail (porta 587) | Decisão do projeto |
| TK-06 | A CLI `client create` roda em outro processo: reinicie a API (ou espere a hora cheia) | Não há aviso entre processos |
| §3 `.esproj` | SDK `1.0.7845509`; `TargetPlatform*` vazios removidos | A solution compila sem eles |
| MR-01 e CI | `dotnet build MainMemo.slnx` não precisa de `npm install` | O build do painel é um passo separado |
| Fase 5 | Equipes, convites e papéis feitos; **OAuth para clientes web não** | Clientes web continuam com token na URL |

## Acrescentado além da especificação

- Administrador do sistema (convida, desativa e promove usuários), sem acesso ao conteúdo dos outros.
- Senha com no mínimo 10 caracteres; bloqueio de 15 minutos após 5 erros; 10 requisições por minuto por IP
  nas rotas sem login.
- Redefinição de senha (link de 1 hora) e troca de e-mail com confirmação no novo endereço.
- CLI `user invite` e `user link`, para quando o e-mail não chega.

## Interpretações e limites

- TK-10 vale ao pé da letra: nos primeiros 10 minutos nada bloqueia, nem nome diferente.
- RN-09 vale também para nomes, títulos e descrições; a checagem de segredo (RN-15) também.
- Não há segundo fator de autenticação.
- Entrada e saída de membros de equipe não geram evento de auditoria.
- Não há como excluir ou renomear uma equipe, nem excluir um usuário (só desativar).
- As chaves de sessão ficam no banco sem cifra: quem tem acesso ao banco consegue forjar uma sessão.
