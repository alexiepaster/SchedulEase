CREATE DATABASE schedulease_db;

CREATE TABLE buildings (
  building_id INT PRIMARY KEY,
  NAME VARCHAR(100) NOT NULL
);

CREATE TABLE users (
  user_id VARCHAR(20) PRIMARY KEY,
  NAME VARCHAR(100) NOT NULL,
  PASSWORD VARCHAR(255) NOT NULL,
  ROLE ENUM('Teacher','Student') NOT NULL
);

CREATE TABLE classrooms (
  room_id VARCHAR(30) PRIMARY KEY,
  building_id INT NOT NULL,
  NAME VARCHAR(50) NOT NULL,
  capacity INT NOT NULL,
  equipment VARCHAR(200) DEFAULT 'None',
  STATUS ENUM('Available','Occupied','Reserved') NOT NULL DEFAULT 'Available',
  UNIQUE (building_id, NAME),
  FOREIGN KEY (building_id) REFERENCES buildings(building_id)
);

CREATE TABLE class_sessions (
  session_id INT AUTO_INCREMENT PRIMARY KEY,
  room_id VARCHAR(30) NOT NULL,
  teacher_id VARCHAR(20) NOT NULL,
  class_code VARCHAR(20) NOT NULL,
  SUBJECT VARCHAR(100) NOT NULL,
  section VARCHAR(20) NOT NULL,
  duration_minutes INT NOT NULL,
  start_time DATETIME NOT NULL,
  end_time DATETIME NULL,
  FOREIGN KEY (room_id) REFERENCES classrooms(room_id),
  FOREIGN KEY (teacher_id) REFERENCES users(user_id)
);

INSERT INTO buildings VALUES
 (1,'Main Building'),(2,'Science & Tech Wing'),(3,'CS Lab Annex');

INSERT INTO users VALUES
 ('T-2026-041','Prof. Elena Reyes','SchedulEase2026','Teacher'),
 ('T-2026-052','Dr. Ramon Navarro','SchedulEase2026','Teacher'),
 ('2025-10482','Marco Santos','SchedulEase2026','Student');

INSERT INTO classrooms (room_id, building_id, NAME, capacity, equipment) VALUES
 ('B1-Room-101',1,'Room 101',45,'Smart TV, Whiteboard, AC'),
 ('B1-Room-102',1,'Room 102',50,'Dual Projector, AC'),
 ('B3-Lab-A1',3,'Lab A1',32,'36 Workstations, Fiber LAN');