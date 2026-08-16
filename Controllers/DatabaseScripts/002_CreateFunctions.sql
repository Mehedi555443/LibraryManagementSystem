-- ================================================================
-- DATABASE: LibraryManagementSystem
-- SCRIPT: 002_CreateFunctions.sql
-- PURPOSE: All database functions
-- ================================================================

SET SERVEROUTPUT ON;

CREATE OR REPLACE FUNCTION fn_CalculateFine(
    p_DueDate       IN  TIMESTAMP,
    p_ReturnDate    IN  TIMESTAMP
) RETURN NUMBER
IS
    v_FinePerDay    NUMBER;
    v_DaysOverdue   NUMBER;
    v_Result        NUMBER := 0;
BEGIN
    IF p_ReturnDate <= p_DueDate THEN
        RETURN 0;
    END IF;

    BEGIN
        SELECT NVL(fineperday, 5.00) INTO v_FinePerDay
        FROM librarysettings
        WHERE id = 1;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            v_FinePerDay := 5.00;
    END;

    v_DaysOverdue := CEIL(EXTRACT(DAY FROM (p_ReturnDate - p_DueDate)));
    v_Result := v_DaysOverdue * v_FinePerDay;
    
    RETURN v_Result;
END fn_CalculateFine;
/

CREATE OR REPLACE FUNCTION fn_GetActiveLoanCount(
    p_UserId IN NUMBER
) RETURN NUMBER
IS
    v_Count NUMBER := 0;
BEGIN
    SELECT COUNT(*) INTO v_Count
    FROM loans
    WHERE userid = p_UserId AND status = 'Borrowed';
    
    RETURN v_Count;
END fn_GetActiveLoanCount;
/

CREATE OR REPLACE FUNCTION fn_CanUserBorrow(
    p_UserId IN NUMBER
) RETURN VARCHAR2
IS
    v_ActiveLoans       NUMBER;
    v_MaxBooksPerUser   NUMBER;
BEGIN
    BEGIN
        SELECT NVL(maxbooksperuser, 3) INTO v_MaxBooksPerUser
        FROM librarysettings
        WHERE id = 1;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            v_MaxBooksPerUser := 3;
    END;

    v_ActiveLoans := fn_GetActiveLoanCount(p_UserId);
    
    IF v_ActiveLoans >= v_MaxBooksPerUser THEN
        RETURN 'NO';
    END IF;
    
    RETURN 'YES';
END fn_CanUserBorrow;
/

CREATE OR REPLACE FUNCTION fn_GetBookAvailabilityStatus(
    p_BookId IN NUMBER
) RETURN VARCHAR2
IS
    v_AvailableCopies   NUMBER;
    v_TotalCopies       NUMBER;
    v_BorrowedCount     NUMBER;
    v_ReservedCount     NUMBER;
BEGIN
    SELECT totalcopies, availablecopies
    INTO v_TotalCopies, v_AvailableCopies
    FROM books
    WHERE bookid = p_BookId;

    IF v_AvailableCopies > 0 THEN
        RETURN 'Available (' || v_AvailableCopies || ' of ' || v_TotalCopies || ' copies)';
    END IF;

    SELECT COUNT(*) INTO v_BorrowedCount
    FROM loans
    WHERE bookid = p_BookId AND status = 'Borrowed';

    IF v_BorrowedCount = v_TotalCopies THEN
        SELECT COUNT(*) INTO v_ReservedCount
        FROM reservations
        WHERE bookid = p_BookId AND status IN ('Pending', 'Ready');
        
        IF v_ReservedCount > 0 THEN
            RETURN 'Unavailable (' || v_ReservedCount || ' reservations waiting)';
        ELSE
            RETURN 'Unavailable (All copies borrowed)';
        END IF;
    END IF;

    RETURN 'Unavailable';
END fn_GetBookAvailabilityStatus;
/

CREATE OR REPLACE FUNCTION fn_GetDaysOverdue(
    p_LoanId IN NUMBER
) RETURN NUMBER
IS
    v_DueDate       TIMESTAMP;
    v_ReturnDate    TIMESTAMP;
    v_Result        NUMBER := 0;
BEGIN
    SELECT duedate, returndate
    INTO v_DueDate, v_ReturnDate
    FROM loans
    WHERE loanid = p_LoanId;

    IF v_ReturnDate IS NULL THEN
        v_ReturnDate := CURRENT_TIMESTAMP;
    END IF;

    IF v_ReturnDate <= v_DueDate THEN
        RETURN 0;
    END IF;

    v_Result := CEIL(EXTRACT(DAY FROM (v_ReturnDate - v_DueDate)));
    
    RETURN v_Result;
END fn_GetDaysOverdue;
/

CREATE OR REPLACE FUNCTION fn_GetUnpaidFinesTotal(
    p_UserId IN NUMBER
) RETURN NUMBER
IS
    v_Total NUMBER := 0;
BEGIN
    SELECT NVL(SUM(f.amount), 0) INTO v_Total
    FROM fines f
    JOIN loans l ON f.loanid = l.loanid
    WHERE l.userid = p_UserId AND f.ispaid = 0;
    
    RETURN v_Total;
END fn_GetUnpaidFinesTotal;
/

CREATE OR REPLACE FUNCTION fn_GetFavoriteCategory(
    p_UserId IN NUMBER
) RETURN NUMBER
IS
    v_CategoryId NUMBER := NULL;
BEGIN
    BEGIN
        SELECT b.categoryid INTO v_CategoryId
        FROM loans l
        JOIN books b ON l.bookid = b.bookid
        WHERE l.userid = p_UserId
        GROUP BY b.categoryid
        ORDER BY COUNT(l.loanid) DESC
        FETCH FIRST 1 ROW ONLY;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RETURN NULL;
    END;
    
    RETURN v_CategoryId;
END fn_GetFavoriteCategory;
/

CREATE OR REPLACE FUNCTION fn_GetMemberStatus(
    p_UserId IN NUMBER
) RETURN VARCHAR2
IS
    v_ActiveLoans       NUMBER;
    v_UnpaidFines       NUMBER;
    v_Status            VARCHAR2(50);
BEGIN
    SELECT COUNT(*) INTO v_ActiveLoans
    FROM users
    WHERE userid = p_UserId AND isactive = 1;

    IF v_ActiveLoans = 0 THEN
        RETURN 'INACTIVE';
    END IF;

    v_ActiveLoans := fn_GetActiveLoanCount(p_UserId);
    v_UnpaidFines := fn_GetUnpaidFinesTotal(p_UserId);

    IF v_UnpaidFines > 0 AND v_ActiveLoans > 0 THEN
        v_Status := 'Has fines and active loans';
    ELSIF v_UnpaidFines > 0 THEN
        v_Status := 'Has unpaid fines';
    ELSIF v_ActiveLoans > 0 THEN
        v_Status := 'Active borrower';
    ELSE
        v_Status := 'Active (no current loans)';
    END IF;

    RETURN v_Status;
END fn_GetMemberStatus;
/

SELECT 
    OBJECT_NAME,
    OBJECT_TYPE,
    STATUS,
    CREATED,
    LAST_DDL_TIME
FROM USER_OBJECTS
WHERE OBJECT_TYPE = 'FUNCTION'
ORDER BY OBJECT_NAME;

SELECT COUNT(*) AS TotalFunctions
FROM USER_OBJECTS
WHERE OBJECT_TYPE = 'FUNCTION';

PROMPT ================================================================
PROMPT All functions created successfully!
PROMPT Total functions: 8
PROMPT ================================================================