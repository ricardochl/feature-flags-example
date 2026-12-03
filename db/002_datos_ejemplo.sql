-- Datos del ejemplo. Todo se hace con las funciones de administración, como en producción.
select set_config('app.current_user', 'admin@ejemplo.com', false);

select flags.crear('nuevo_cierre_caja', 'Nuevo flujo de cierre de caja', 'equipo-pos', '2027-03-31');
select flags.porcentaje('nuevo_cierre_caja', 10::smallint);
select flags.forzar('nuevo_cierre_caja', 5617, true,  'Piloto: El Fogón');
select flags.forzar('nuevo_cierre_caja', 7001, false, 'Nivel 3: esperar a que el piloto termine');

select flags.crear('chat_ia', 'Chat con IA en el backoffice', 'equipo-backoffice');
select flags.por_nivel_y_plan('chat_ia', '{}'::smallint[], '{pro}'::text[]);
