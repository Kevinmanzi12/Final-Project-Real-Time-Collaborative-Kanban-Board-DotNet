CREATE DATABASE IF NOT EXISTS realtime_kanban_db;
USE realtime_kanban_db;

CREATE TABLE IF NOT EXISTS users (
    user_id INT AUTO_INCREMENT PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL,
    email VARCHAR(120) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS boards (
    board_id INT AUTO_INCREMENT PRIMARY KEY,
    title VARCHAR(120) NOT NULL,
    owner_id INT NOT NULL,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (owner_id) REFERENCES users(user_id)
);

CREATE TABLE IF NOT EXISTS board_members (
    member_id INT AUTO_INCREMENT PRIMARY KEY,
    board_id INT NOT NULL,
    user_id INT NOT NULL,
    role VARCHAR(20) NOT NULL DEFAULT 'Viewer',
    UNIQUE KEY uq_board_user (board_id, user_id),
    FOREIGN KEY (board_id) REFERENCES boards(board_id) ON DELETE CASCADE,
    FOREIGN KEY (user_id) REFERENCES users(user_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS columns (
    column_id INT AUTO_INCREMENT PRIMARY KEY,
    board_id INT NOT NULL,
    title VARCHAR(80) NOT NULL,
    order_index INT NOT NULL DEFAULT 0,
    FOREIGN KEY (board_id) REFERENCES boards(board_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS cards (
    card_id INT AUTO_INCREMENT PRIMARY KEY,
    column_id INT NOT NULL,
    title VARCHAR(150) NOT NULL,
    description TEXT,
    position INT NOT NULL DEFAULT 0,
    assignee_id INT NULL,
    version INT NOT NULL DEFAULT 1,
    created_by INT NOT NULL,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (column_id) REFERENCES columns(column_id) ON DELETE CASCADE,
    FOREIGN KEY (assignee_id) REFERENCES users(user_id) ON DELETE SET NULL,
    FOREIGN KEY (created_by) REFERENCES users(user_id)
);

CREATE TABLE IF NOT EXISTS activity_logs (
    log_id INT AUTO_INCREMENT PRIMARY KEY,
    board_id INT NOT NULL,
    card_id INT NULL,
    user_id INT NOT NULL,
    action VARCHAR(50) NOT NULL,
    details VARCHAR(255) NOT NULL DEFAULT '',
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (board_id) REFERENCES boards(board_id) ON DELETE CASCADE,
    FOREIGN KEY (card_id) REFERENCES cards(card_id) ON DELETE SET NULL,
    FOREIGN KEY (user_id) REFERENCES users(user_id)
);

INSERT INTO users (full_name, email, password_hash)
VALUES ('Demo Owner', 'owner@demo.com', '062TFbe+XdU7MaJzs7Orpd7+cAgIMFqhajBit2ZYp5E=');

INSERT INTO boards (title, owner_id) VALUES ('Sample Project Board', 1);

INSERT INTO board_members (board_id, user_id, role) VALUES (1, 1, 'Owner');

INSERT INTO columns (board_id, title, order_index) VALUES (1, 'To Do', 1);
INSERT INTO columns (board_id, title, order_index) VALUES (1, 'Doing', 2);
INSERT INTO columns (board_id, title, order_index) VALUES (1, 'Done', 3);

INSERT INTO cards (column_id, title, description, position, assignee_id, version, created_by)
VALUES (1, 'Setup project', 'Create the base MVC project and database connection.', 1, 1, 1, 1);

INSERT INTO cards (column_id, title, description, position, assignee_id, version, created_by)
VALUES (2, 'Build board page', 'Show columns and cards on the kanban screen.', 1, 1, 1, 1);

INSERT INTO activity_logs (board_id, card_id, user_id, action, details)
VALUES (1, 1, 1, 'Created', 'Demo card was created.');
