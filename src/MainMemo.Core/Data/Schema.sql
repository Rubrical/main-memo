create extension if not exists unaccent;

-- Remove acento, junta plurais que o stemmer português separa (decisões -> decisao)
-- e corta o "s" final (jobs -> job).
-- unaccent() é STABLE; o wrapper IMMUTABLE permite usá-la em coluna gerada.
create function f_normalize(text) returns text
  language sql immutable strict parallel safe
  as $$ select regexp_replace(
              regexp_replace(public.unaccent('public.unaccent'::regdictionary, lower($1)),
                             '(oes|aes|aos)\M', 'ao', 'g'),
              '([a-z]{2,})s\M', '\1', 'g') $$;

-- Chave de unicidade de nomes: "Decisões", "decisões" e "decisoes" são o mesmo nome.
create function f_name_key(text) returns text
  language sql immutable strict parallel safe
  as $$ select lower(public.unaccent('public.unaccent'::regdictionary, btrim($1))) $$;

-- Identidade ---------------------------------------------------------------
create table app_user (
  id           bigint generated always as identity primary key,
  email        text not null,
  display_name text not null,
  time_zone    text not null default 'America/Sao_Paulo',
  created_at   timestamptz not null default now()
);
create unique index ux_app_user_email on app_user (lower(email));

create table workspace (
  id         bigint generated always as identity primary key,
  kind       text not null check (kind in ('personal','team')),
  name       text not null check (length(name) between 1 and 60),
  created_by bigint not null references app_user(id),
  created_at timestamptz not null default now()
);
create unique index ux_workspace_personal on workspace (created_by) where kind = 'personal';

create table workspace_member (
  workspace_id bigint not null references workspace(id) on delete cascade,
  user_id      bigint not null references app_user(id) on delete cascade,
  role         text not null check (role in ('admin','member')),
  joined_at    timestamptz not null default now(),
  primary key (workspace_id, user_id)
);
create index ix_member_user on workspace_member (user_id);

create table workspace_invite (            -- usada só na fase 5
  id           bigint generated always as identity primary key,
  workspace_id bigint not null references workspace(id) on delete cascade,
  email        text not null,
  role         text not null check (role in ('admin','member')),
  token_hash   bytea not null unique,
  invited_by   bigint not null references app_user(id),
  expires_at   timestamptz not null,
  accepted_at  timestamptz,
  revoked_at   timestamptz
);

-- Clientes e tokens --------------------------------------------------------
create table api_client (
  id                bigint generated always as identity primary key,
  user_id           bigint not null references app_user(id) on delete cascade,
  name              text not null,                       -- "Claude Code - notebook"
  transport         text not null check (transport in ('header','url')),
  token_hash        bytea not null unique,               -- SHA-256 do token
  token_prefix      text not null,                       -- 8 primeiros caracteres, para o painel
  permissions       text[] not null,
  status            text not null default 'active' check (status in ('active','blocked','revoked')),
  bound_client_name text,
  bound_ua_families text[] not null default '{}',
  bound_at          timestamptz,
  blocked_reason    text,
  last_used_at      timestamptz,
  created_at        timestamptz not null default now(),
  check (permissions <@ array['memory:read','memory:write','memory:delete','jobs']),
  check (transport = 'header' or not permissions @> array['memory:delete'])
);
create index ix_api_client_user on api_client (user_id);

create table security_event (
  id         bigint generated always as identity primary key,
  client_id  bigint references api_client(id) on delete set null,
  kind       text not null check (kind in ('bound','mismatch_blocked','unblocked','revoked','rotated')),
  detail     jsonb not null default '{}',                -- nunca contém token nem URL
  created_at timestamptz not null default now()
);

-- Conhecimento -------------------------------------------------------------
-- workspace_id se repete em todos os níveis. As chaves compostas garantem no banco
-- que nada de um workspace aponte para outro, e a permissão vira um filtro simples.
create table area (
  id           bigint generated always as identity primary key,
  workspace_id bigint not null references workspace(id),
  name         text not null check (length(btrim(name)) between 1 and 60),
  description  text check (length(description) <= 300),
  created_by   bigint not null references app_user(id),
  created_at   timestamptz not null default now(),
  unique (id, workspace_id)
);
create unique index ux_area_name on area (workspace_id, f_name_key(name));

create table topic (
  id           bigint generated always as identity primary key,
  workspace_id bigint not null references workspace(id),
  area_id      bigint not null,
  name         text not null check (length(btrim(name)) between 1 and 60),
  description  text check (length(description) <= 300),
  created_by   bigint not null references app_user(id),
  created_at   timestamptz not null default now(),
  foreign key (area_id, workspace_id) references area (id, workspace_id),
  unique (id, workspace_id)
);
create unique index ux_topic_name on topic (area_id, f_name_key(name));

create table subtopic (
  id           bigint generated always as identity primary key,
  workspace_id bigint not null references workspace(id),
  topic_id     bigint not null,
  name         text not null check (length(btrim(name)) between 1 and 60),
  description  text check (length(description) <= 300),
  created_by   bigint not null references app_user(id),
  created_at   timestamptz not null default now(),
  foreign key (topic_id, workspace_id) references topic (id, workspace_id),
  unique (id, workspace_id)
);
create unique index ux_subtopic_name on subtopic (topic_id, f_name_key(name));

create table memory (
  id           bigint generated always as identity primary key,
  workspace_id bigint not null references workspace(id),
  subtopic_id  bigint not null,
  content      text not null check (length(content) between 1 and 2000),
  external     boolean not null default false,           -- veio de página, e-mail ou documento
  version      int  not null default 1,
  created_by   bigint not null references app_user(id),
  created_at   timestamptz not null default now(),
  updated_by   bigint not null references app_user(id),
  updated_via  bigint references api_client(id) on delete set null,   -- null = painel
  updated_at   timestamptz not null default now(),       -- quando a versão atual foi escrita
  deleted_at   timestamptz,
  deleted_by   bigint references app_user(id),
  search_vector tsvector generated always as (
    to_tsvector('portuguese', content) || to_tsvector('portuguese', f_normalize(content))
  ) stored,
  foreign key (subtopic_id, workspace_id) references subtopic (id, workspace_id),
  unique (id, workspace_id),
  check ((deleted_at is null) = (deleted_by is null))
);
create index ix_memory_subtopic on memory (subtopic_id, id);
create unique index ux_memory_duplicate on memory (subtopic_id, md5(content)) where deleted_at is null;
create index ix_memory_trash on memory (deleted_at) where deleted_at is not null;
create index ix_memory_search on memory using gin (search_vector);

-- Grafo: source -> target
--   part         target é uma parte de source (a memória descrição)
--   continuation target continua o texto de source
create table memory_link (
  workspace_id bigint not null,
  source_id    bigint not null,
  target_id    bigint not null,
  kind         text not null check (kind in ('part','continuation')),
  position     int  not null default 0,                  -- ordem das partes
  created_by   bigint not null references app_user(id),
  created_via  bigint references api_client(id) on delete set null,
  created_at   timestamptz not null default now(),
  primary key (source_id, target_id),
  foreign key (source_id, workspace_id) references memory (id, workspace_id) on delete cascade,
  foreign key (target_id, workspace_id) references memory (id, workspace_id) on delete cascade,
  check (source_id <> target_id)
);
create index ix_link_target on memory_link (target_id);
create unique index ux_link_next on memory_link (source_id) where kind = 'continuation';
create unique index ux_link_previous on memory_link (target_id) where kind = 'continuation';

-- Só versões SUBSTITUÍDAS. A versão atual vive em memory.
create table memory_version (
  memory_id   bigint not null references memory(id) on delete cascade,
  version     int  not null,
  content     text not null,
  external    boolean not null,
  written_at  timestamptz not null,
  written_by  bigint not null references app_user(id),
  written_via bigint references api_client(id) on delete set null,
  primary key (memory_id, version)
);

-- Trilha sem conteúdo. Sem FK para a entidade: sobrevive ao expurgo.
create table audit_event (
  id           bigint generated always as identity primary key,
  workspace_id bigint not null references workspace(id),
  entity       text not null check (entity in ('area','topic','subtopic','memory')),
  entity_id    bigint not null,
  action       text not null check (action in ('created','updated','moved','linked','unlinked',
                                               'deleted','restored','reverted','purged')),
  version      int,
  related_id   bigint,                                   -- a outra memória, em linked/unlinked
  actor_id     bigint references app_user(id),           -- null = rotina automática
  client_id    bigint references api_client(id) on delete set null,
  created_at   timestamptz not null default now()
);
create index ix_event_entity on audit_event (entity, entity_id, id);

-- Jobs (sempre pessoais) ---------------------------------------------------
create table job (
  id              bigint generated always as identity primary key,
  user_id         bigint not null references app_user(id) on delete cascade,
  kind            text not null check (kind in ('reminder','task')),
  title           text not null check (length(title) between 1 and 200),
  body            text check (length(body) <= 2000),
  status          text not null check (status in ('scheduled','sending','sent','failed','open','done','cancelled')),
  due_at          timestamptz,                           -- próxima ocorrência, em UTC
  time_zone       text,
  recurrence      text not null default 'none' check (recurrence in ('none','daily','weekly','monthly','yearly')),
  anchor_local    timestamp,                             -- data/hora local original da série
  attempts        int not null default 0,
  sending_since   timestamptz,
  last_sent_at    timestamptz,
  last_error      text,
  result          text check (length(result) <= 2000),   -- preenchido ao concluir uma pendência
  version         int not null default 1,
  created_via     bigint references api_client(id) on delete set null,
  created_at      timestamptz not null default now(),
  completed_at    timestamptz,
  check (kind = 'task'     or (due_at is not null and time_zone is not null and anchor_local is not null)),
  check (kind = 'reminder' or recurrence = 'none'),
  check (kind = 'reminder' and status in ('scheduled','sending','sent','failed','cancelled')
      or kind = 'task'     and status in ('open','done','cancelled'))
);
create index ix_job_due on job (due_at) where kind = 'reminder' and status in ('scheduled','sending');
create index ix_job_user on job (user_id, kind, status);
