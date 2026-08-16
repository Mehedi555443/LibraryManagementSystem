-- ================================================================
-- DATABASE: LibraryManagementSystem
-- SCRIPT: 000_CreateSequences.sql
-- PURPOSE: Create sequences for auto-increment and triggers
-- ================================================================

SET SERVEROUTPUT ON;

PROMPT ================================================================
PROMPT CREATING SEQUENCES FOR AUTO-INCREMENT
PROMPT ================================================================

-- ── Drop existing sequences (if any) ──────────────────────────────
BEGIN
    FOR seq IN (SELECT sequence_name FROM user_sequences) LOOP
        EXECUTE IMMEDIATE 'DROP SEQUENCE ' || seq.sequence_name;
    END LOOP;
END;
/

-- ── Create sequences ───────────────────────────────────────────────
CREATE SEQUENCE SEQ_AUTHORS START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE SEQ_BOOKS START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE SEQ_CATEGORIES START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE SEQ_DEPARTMENTS START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE SEQ_FINES START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE SEQ_LOANS START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE SEQ_RESERVATIONS START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE SEQ_ROLES START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE SEQ_USERS START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE SEQ_LIBRARY_SETTINGS START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;

PROMPT Sequences created successfully.

-- ── Drop existing triggers (if any) ───────────────────────────────
BEGIN
    FOR trg IN (SELECT trigger_name FROM user_triggers) LOOP
        EXECUTE IMMEDIATE 'DROP TRIGGER ' || trg.trigger_name;
    END LOOP;
END;
/

PROMPT ================================================================
PROMPT CREATING BEFORE-INSERT TRIGGERS FOR AUTO-INCREMENT
PROMPT ================================================================

-- ── Create before-insert triggers for each table ──────────────────

CREATE OR REPLACE TRIGGER TRG_BOOKS_ID
BEFORE INSERT ON books
FOR EACH ROW
BEGIN
    IF :NEW.bookid IS NULL THEN
        SELECT SEQ_BOOKS.NEXTVAL INTO :NEW.bookid FROM DUAL;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER TRG_USERS_ID
BEFORE INSERT ON users
FOR EACH ROW
BEGIN
    IF :NEW.userid IS NULL THEN
        SELECT SEQ_USERS.NEXTVAL INTO :NEW.userid FROM DUAL;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER TRG_AUTHORS_ID
BEFORE INSERT ON authors
FOR EACH ROW
BEGIN
    IF :NEW.authorid IS NULL THEN
        SELECT SEQ_AUTHORS.NEXTVAL INTO :NEW.authorid FROM DUAL;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER TRG_CATEGORIES_ID
BEFORE INSERT ON categories
FOR EACH ROW
BEGIN
    IF :NEW.categoryid IS NULL THEN
        SELECT SEQ_CATEGORIES.NEXTVAL INTO :NEW.categoryid FROM DUAL;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER TRG_DEPARTMENTS_ID
BEFORE INSERT ON departments
FOR EACH ROW
BEGIN
    IF :NEW.departmentid IS NULL THEN
        SELECT SEQ_DEPARTMENTS.NEXTVAL INTO :NEW.departmentid FROM DUAL;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER TRG_FINES_ID
BEFORE INSERT ON fines
FOR EACH ROW
BEGIN
    IF :NEW.fineid IS NULL THEN
        SELECT SEQ_FINES.NEXTVAL INTO :NEW.fineid FROM DUAL;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER TRG_LOANS_ID
BEFORE INSERT ON loans
FOR EACH ROW
BEGIN
    IF :NEW.loanid IS NULL THEN
        SELECT SEQ_LOANS.NEXTVAL INTO :NEW.loanid FROM DUAL;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER TRG_RESERVATIONS_ID
BEFORE INSERT ON reservations
FOR EACH ROW
BEGIN
    IF :NEW.reservationid IS NULL THEN
        SELECT SEQ_RESERVATIONS.NEXTVAL INTO :NEW.reservationid FROM DUAL;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER TRG_ROLES_ID
BEFORE INSERT ON roles
FOR EACH ROW
BEGIN
    IF :NEW.roleid IS NULL THEN
        SELECT SEQ_ROLES.NEXTVAL INTO :NEW.roleid FROM DUAL;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER TRG_LIBRARY_SETTINGS_ID
BEFORE INSERT ON librarysettings
FOR EACH ROW
BEGIN
    IF :NEW.id IS NULL THEN
        SELECT SEQ_LIBRARY_SETTINGS.NEXTVAL INTO :NEW.id FROM DUAL;
    END IF;
END;
/

PROMPT ================================================================
PROMPT All triggers created successfully!
PROMPT ================================================================

-- ── Verification ────────────────────────────────────────────────────
SELECT 
    TRIGGER_NAME,
    TABLE_NAME,
    STATUS
FROM USER_TRIGGERS
WHERE TRIGGER_NAME LIKE 'TRG_%'
ORDER BY TRIGGER_NAME;

PROMPT ================================================================
PROMPT Sequences and triggers setup complete!
PROMPT ================================================================