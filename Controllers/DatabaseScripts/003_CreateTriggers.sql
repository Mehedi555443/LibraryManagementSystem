-- ================================================================
-- DATABASE: LibraryManagementSystem
-- SCRIPT: 003_CreateTriggers.sql
-- PURPOSE: All database triggers for business rules
-- ================================================================

SET SERVEROUTPUT ON;

CREATE OR REPLACE TRIGGER trg_PreventUnavailableBorrow
BEFORE INSERT ON loans
FOR EACH ROW
DECLARE
    v_AvailableCopies   NUMBER;
    v_Status            VARCHAR2(30);
BEGIN
    SELECT availablecopies, status
    INTO v_AvailableCopies, v_Status
    FROM books
    WHERE bookid = :NEW.bookid;

    IF v_Status = 'Unavailable' OR v_AvailableCopies <= 0 THEN
        RAISE_APPLICATION_ERROR(-20001, 
            'Book is currently unavailable. Please create a reservation first.');
    END IF;
END trg_PreventUnavailableBorrow;
/

CREATE OR REPLACE TRIGGER trg_UpdateBookStatusOnLoan
AFTER INSERT ON loans
FOR EACH ROW
BEGIN
    UPDATE books
    SET status = CASE 
        WHEN availablecopies = 0 THEN 'Borrowed'
        ELSE 'Available'
    END,
    updatedat = CURRENT_TIMESTAMP
    WHERE bookid = :NEW.bookid;
END trg_UpdateBookStatusOnLoan;
/

CREATE OR REPLACE TRIGGER trg_UpdateBookStatusOnReturn
AFTER UPDATE ON loans
FOR EACH ROW
WHEN (NEW.status = 'Returned' AND OLD.status = 'Borrowed')
DECLARE
    v_ActiveLoanCount   NUMBER;
BEGIN
    SELECT COUNT(*) INTO v_ActiveLoanCount
    FROM loans
    WHERE bookid = :NEW.bookid AND status = 'Borrowed';

    IF v_ActiveLoanCount = 0 THEN
        UPDATE books
        SET status = CASE 
            WHEN availablecopies > 0 THEN 'Available'
            ELSE 'Unavailable'
        END,
        updatedat = CURRENT_TIMESTAMP
        WHERE bookid = :NEW.bookid;
    ELSE
        UPDATE books
        SET status = 'Borrowed',
        updatedat = CURRENT_TIMESTAMP
        WHERE bookid = :NEW.bookid;
    END IF;
END trg_UpdateBookStatusOnReturn;
/

CREATE OR REPLACE TRIGGER trg_AutoCreateFine
AFTER UPDATE ON loans
FOR EACH ROW
WHEN (NEW.status = 'Returned' AND OLD.status = 'Borrowed' AND NEW.returndate > OLD.duedate)
DECLARE
    v_FineAmount        NUMBER;
    v_FinePerDay        NUMBER;
    v_DaysOverdue       NUMBER;
    v_ExistingFine      NUMBER;
BEGIN
    SELECT COUNT(*) INTO v_ExistingFine
    FROM fines
    WHERE loanid = :NEW.loanid;

    IF v_ExistingFine > 0 THEN
        RETURN;
    END IF;

    BEGIN
        SELECT fineperday INTO v_FinePerDay
        FROM librarysettings
        WHERE id = 1;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            v_FinePerDay := 5.00;
    END;

    v_DaysOverdue := CEIL(EXTRACT(DAY FROM (:NEW.returndate - :OLD.duedate)));
    v_FineAmount := v_DaysOverdue * v_FinePerDay;

    INSERT INTO fines (
        loanid,
        amount,
        finedate,
        ispaid,
        remarks
    ) VALUES (
        :NEW.loanid,
        v_FineAmount,
        :NEW.returndate,
        0,
        'Auto-generated fine: Overdue by ' || v_DaysOverdue || 
        ' days at ' || v_FinePerDay || ' BDT/day.'
    );
END trg_AutoCreateFine;
/

CREATE OR REPLACE TRIGGER trg_PreventLoanWithFines
BEFORE INSERT ON loans
FOR EACH ROW
DECLARE
    v_UnpaidFines   NUMBER;
BEGIN
    SELECT NVL(SUM(f.amount), 0) INTO v_UnpaidFines
    FROM fines f
    JOIN loans l ON f.loanid = l.loanid
    WHERE l.userid = :NEW.userid AND f.ispaid = 0;

    IF v_UnpaidFines > 0 THEN
        RAISE_APPLICATION_ERROR(-20002, 
            'User has unpaid fines of ' || v_UnpaidFines || 
            ' BDT. Please clear fines before issuing new loans.');
    END IF;
END trg_PreventLoanWithFines;
/

CREATE OR REPLACE TRIGGER trg_ValidateReservationExpiry
BEFORE UPDATE ON reservations
FOR EACH ROW
WHEN (NEW.status = 'Ready')
BEGIN
    IF :NEW.expirydate IS NULL THEN
        :NEW.expirydate := CURRENT_TIMESTAMP + INTERVAL '24' HOUR;
    END IF;
END trg_ValidateReservationExpiry;
/

CREATE OR REPLACE TRIGGER trg_AuditLoanOperations
AFTER INSERT OR UPDATE OR DELETE ON loans
FOR EACH ROW
DECLARE
    v_Operation     VARCHAR2(10);
    v_UserId        NUMBER;
    v_Details       VARCHAR2(500);
BEGIN
    IF INSERTING THEN
        v_Operation := 'INSERT';
        v_UserId := :NEW.userid;
        v_Details := 'New loan for Book ' || :NEW.bookid || 
                     ' by User ' || :NEW.userid || 
                     ' due ' || :NEW.duedate;
    ELSIF UPDATING THEN
        v_Operation := 'UPDATE';
        v_UserId := :NEW.userid;
        v_Details := 'Updated loan status from ' || :OLD.status || 
                     ' to ' || :NEW.status;
    ELSIF DELETING THEN
        v_Operation := 'DELETE';
        v_UserId := :OLD.userid;
        v_Details := 'Deleted loan ' || :OLD.loanid;
    END IF;

    DBMS_OUTPUT.PUT_LINE('AUDIT: ' || v_Operation || ' | ' || v_Details);
END trg_AuditLoanOperations;
/

CREATE OR REPLACE TRIGGER trg_PreventDuplicateReservation
BEFORE INSERT ON reservations
FOR EACH ROW
DECLARE
    v_ExistingCount NUMBER;
BEGIN
    SELECT COUNT(*) INTO v_ExistingCount
    FROM reservations
    WHERE userid = :NEW.userid 
      AND bookid = :NEW.bookid 
      AND status IN ('Pending', 'Ready');

    IF v_ExistingCount > 0 THEN
        RAISE_APPLICATION_ERROR(-20003, 
            'User already has an active reservation for this book.');
    END IF;
END trg_PreventDuplicateReservation;
/

CREATE OR REPLACE TRIGGER trg_UpdateCopiesOnReserveClaim
AFTER UPDATE ON reservations
FOR EACH ROW
WHEN (NEW.status = 'Claimed' AND OLD.status = 'Ready')
BEGIN
    DBMS_OUTPUT.PUT_LINE('Reservation ' || :NEW.reservationid || ' claimed.');
END trg_UpdateCopiesOnReserveClaim;
/

CREATE OR REPLACE TRIGGER trg_ValidateLoanDueDate
BEFORE INSERT ON loans
FOR EACH ROW
BEGIN
    IF :NEW.duedate <= CURRENT_TIMESTAMP THEN
        RAISE_APPLICATION_ERROR(-20004, 
            'Due date must be in the future.');
    END IF;
END trg_ValidateLoanDueDate;
/

SELECT 
    TRIGGER_NAME,
    TABLE_NAME,
    STATUS,
    TRIGGER_TYPE,
    ACTION_TYPE
FROM USER_TRIGGERS
ORDER BY TRIGGER_NAME;

SELECT COUNT(*) AS TotalTriggers
FROM USER_TRIGGERS;

SELECT TRIGGER_NAME, STATUS
FROM USER_TRIGGERS
WHERE STATUS = 'INVALID';

PROMPT ================================================================
PROMPT All triggers created successfully!
PROMPT Total triggers: 10
PROMPT ================================================================