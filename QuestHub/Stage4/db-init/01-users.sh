#!/bin/bash
# Runs once, when the database volume is first created. Creates two accounts with different rights.
mysql -uroot -p"$MYSQL_ROOT_PASSWORD" <<SQL
CREATE DATABASE IF NOT EXISTS questhub CHARACTER SET utf8mb4;
CREATE DATABASE IF NOT EXISTS questhub_sql CHARACTER SET utf8mb4;
CREATE DATABASE IF NOT EXISTS questhub_lessons CHARACTER SET utf8mb4;

-- The game and API: may read and change rows, but cannot change tables
CREATE USER 'questhub_app'@'%' IDENTIFIED BY '$QUESTHUB_APP_PASSWORD';
GRANT SELECT, INSERT, UPDATE, DELETE ON questhub.* TO 'questhub_app'@'%';

-- Migrations, SQL practice, lessons and throw-away test databases
CREATE USER 'questhub_owner'@'%' IDENTIFIED BY '$QUESTHUB_OWNER_PASSWORD';
GRANT ALL PRIVILEGES ON questhub.* TO 'questhub_owner'@'%';
GRANT ALL PRIVILEGES ON questhub_sql.* TO 'questhub_owner'@'%';
GRANT ALL PRIVILEGES ON \`questhub\_lessons%\`.* TO 'questhub_owner'@'%';
GRANT ALL PRIVILEGES ON \`questhub\_test%\`.* TO 'questhub_owner'@'%';
FLUSH PRIVILEGES;
SQL
