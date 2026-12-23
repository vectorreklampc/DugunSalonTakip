CREATE TABLE app_user (
    id uuid PRIMARY KEY,
    -- In the one spelling of Domain's EmailAddress.
    email text NOT NULL UNIQUE,
    full_name text NOT NULL,
    password_hash text NOT NULL,
    password_is_temporary boolean NOT NULL,
    created_at timestamptz NOT NULL
);

CREATE TABLE user_session (
    -- SHA-256 of the token; the token itself is only in the user's browser.
    token_hash bytea PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES app_user (id),
    started_at timestamptz NOT NULL,
    last_used_at timestamptz NOT NULL
);

CREATE INDEX user_session_user_id ON user_session (user_id);

CREATE TABLE sign_in_attempt (
    -- SHA-256 of what was typed as the email: it may belong to no user, or be a password typed in the wrong field.
    email_hash bytea PRIMARY KEY,
    -- Oldest first; Domain's SignInThrottle decides what they mean.
    failed_at timestamptz[] NOT NULL
);

CREATE TABLE audit_entry (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    happened_at timestamptz NOT NULL,
    operation text NOT NULL,
    user_id uuid NOT NULL REFERENCES app_user (id)
);
