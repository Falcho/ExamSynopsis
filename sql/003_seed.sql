-- Seeds the users table with sample users and returns their generated IDs.
INSERT INTO users (name)
VALUES ('Anna'), ('Bo'), ('Carla')
RETURNING id, name;
