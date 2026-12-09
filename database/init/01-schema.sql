CREATE TABLE IF NOT EXISTS messages (
    id BIGSERIAL PRIMARY KEY,
    user_name TEXT NOT NULL,
    message_text TEXT NOT NULL
);
