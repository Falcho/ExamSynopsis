INSERT INTO users (name)
VALUES ('Anna'), ('Bo'), ('Carla')
RETURNING id, name;