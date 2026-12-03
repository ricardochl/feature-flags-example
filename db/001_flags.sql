-- catalogo · feature flags con tablas propias
-- Script de DbUp: se aplica una sola vez, en orden.

create schema if not exists flags;

-- ─────────────────────────────────────────────────────────────
-- 1. Definición de cada flag
-- ─────────────────────────────────────────────────────────────
create table flags.flags (
    clave         text primary key check (clave ~ '^[a-z0-9_]+$'),
    descripcion   text        not null,
    default_on    boolean     not null default false,
    porcentaje    smallint    not null default 0 check (porcentaje between 0 and 100),
    niveles       smallint[]  not null default '{}',   -- 1 compartido, 2 base dedicada, 3 infra dedicada
    planes        text[]      not null default '{}',
    apagado       boolean     not null default false,  -- apagado de emergencia: gana sobre todo
    dueno         text        not null,
    fecha_retiro  date,                                -- cuándo se espera borrar el flag
    creado        timestamptz not null default now(),
    actualizado   timestamptz not null default now()
);

-- ─────────────────────────────────────────────────────────────
-- 2. Excepciones por organización
-- ─────────────────────────────────────────────────────────────
create table flags.overrides (
    clave            text    not null references flags.flags (clave) on delete cascade,
    codorganizacion  bigint  not null,
    valor            boolean not null,
    motivo           text    not null,
    creado           timestamptz not null default now(),
    primary key (clave, codorganizacion)
);

-- ─────────────────────────────────────────────────────────────
-- 3. Versión: sube con cada cambio. Las APIs la revisan cada pocos
--    segundos y solo recargan las reglas cuando cambió.
-- ─────────────────────────────────────────────────────────────
create table flags.version (
    id     smallint primary key default 1 check (id = 1),
    valor  bigint   not null
);
insert into flags.version values (1, 1);

-- ─────────────────────────────────────────────────────────────
-- 4. Auditoría: quién cambió qué y cuándo
-- ─────────────────────────────────────────────────────────────
create table flags.auditoria (
    id         bigserial primary key,
    cuando     timestamptz not null default now(),
    quien      text        not null,
    tabla      text        not null,
    operacion  text        not null,
    antes      jsonb,
    despues    jsonb
);

create function flags.registrar_cambio() returns trigger
language plpgsql as $$
begin
    insert into flags.auditoria (quien, tabla, operacion, antes, despues)
    values (
        -- app.current_user lo fija la aplicación al abrir la conexión
        coalesce(nullif(current_setting('app.current_user', true), ''), session_user),
        tg_table_name,
        tg_op,
        case when tg_op in ('UPDATE', 'DELETE') then to_jsonb(old) end,
        case when tg_op in ('INSERT', 'UPDATE') then to_jsonb(new) end
    );
    update flags.version set valor = valor + 1 where id = 1;
    return coalesce(new, old);
end $$;

create trigger auditoria_flags after insert or update or delete on flags.flags
    for each row execute function flags.registrar_cambio();
create trigger auditoria_overrides after insert or update or delete on flags.overrides
    for each row execute function flags.registrar_cambio();

-- ─────────────────────────────────────────────────────────────
-- 5. Funciones de administración: así se manejan los flags
--    mientras no haya pantalla. La pantalla, cuando exista, llama a estas mismas.
-- ─────────────────────────────────────────────────────────────
create function flags.crear(p_clave text, p_descripcion text, p_dueno text, p_fecha_retiro date default null)
returns void language sql as $$
    insert into flags.flags (clave, descripcion, dueno, fecha_retiro)
    values (p_clave, p_descripcion, p_dueno, p_fecha_retiro);
$$;

-- Encender o apagar para una organización (override).
create function flags.forzar(p_clave text, p_org bigint, p_valor boolean, p_motivo text)
returns void language sql as $$
    insert into flags.overrides (clave, codorganizacion, valor, motivo)
    values (p_clave, p_org, p_valor, p_motivo)
    on conflict (clave, codorganizacion)
    do update set valor = excluded.valor, motivo = excluded.motivo, creado = now();
$$;

create function flags.quitar_forzado(p_clave text, p_org bigint)
returns void language sql as $$
    delete from flags.overrides where clave = p_clave and codorganizacion = p_org;
$$;

create function flags.porcentaje(p_clave text, p_porcentaje smallint)
returns void language sql as $$
    update flags.flags set porcentaje = p_porcentaje, actualizado = now() where clave = p_clave;
$$;

create function flags.por_nivel_y_plan(p_clave text, p_niveles smallint[], p_planes text[])
returns void language sql as $$
    update flags.flags set niveles = p_niveles, planes = p_planes, actualizado = now() where clave = p_clave;
$$;

-- Apagado de emergencia: en segundos todas las APIs vuelven al comportamiento anterior.
create function flags.apagar(p_clave text)
returns void language sql as $$
    update flags.flags set apagado = true, actualizado = now() where clave = p_clave;
$$;

create function flags.reactivar(p_clave text)
returns void language sql as $$
    update flags.flags set apagado = false, actualizado = now() where clave = p_clave;
$$;

-- Lo que las APIs leen: solo lectura, nada más.
-- grant usage on schema flags to catalogo_lector;
-- grant select on flags.flags, flags.overrides, flags.version to catalogo_lector;
-- Las funciones de administración, solo para catalogo_admin:
-- grant execute on all functions in schema flags to catalogo_admin;
