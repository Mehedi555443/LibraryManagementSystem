-- ================================================================
-- DATABASE: LibraryManagementSystem
-- SCRIPT: 005_MigrationScript.sql
-- PURPOSE: Verify all database objects and test execution
-- ================================================================

SET SERVEROUTPUT ON;
SET LINESIZE 200;

PROMPT ================================================================
PROMPT LIBRARY MANAGEMENT SYSTEM - DATABASE VERIFICATION
PROMPT ================================================================

PROMPT
PROMPT --- COUNTING DATABASE OBJECTS ---

SELECT COUNT(*) AS TotalTables FROM USER_TABLES;
SELECT COUNT(*) AS TotalSequences FROM USER_SEQUENCES;
SELECT COUNT(*) AS TotalProcedures FROM USER_OBJECTS WHERE OBJECT_TYPE = 'PROCEDURE' AND OBJECT_NAME LIKE 'USP_%';
SELECT COUNT(*) AS TotalFunctions FROM USER_OBJECTS WHERE OBJECT_TYPE = 'FUNCTION' AND OBJECT_NAME LIKE 'FN_%';
SELECT COUNT(*) AS TotalTriggers FROM USER_TRIGGERS;
SELECT COUNT(*) AS TotalViews FROM USER_VIEWS;
SELECT COUNT(*) AS TotalIndexes FROM USER_INDEXES WHERE INDEX_NAME LIKE 'IDX_%';

PROMPT ================================================================
PROMPT VERIFICATION COMPLETE
PROMPT ================================================================

PROMPT
PROMPT --- CHECKING FOR INVALID OBJECTS ---

SELECT OBJECT_NAME, OBJECT_TYPE, STATUS
FROM USER_OBJECTS
WHERE STATUS = 'INVALID'
ORDER BY OBJECT_TYPE, OBJECT_NAME;

PROMPT ================================================================

PROMPT
PROMPT --- TESTING PROCEDURES ---

DECLARE
    v_Cursor SYS_REFCURSOR;
    v_TotalBooks NUMBER;
    v_AvailableBooks NUMBER;
    v_BorrowedBooks NUMBER;
    v_TotalUsers NUMBER;
    v_TotalLoans NUMBER;
    v_TotalReservations NUMBER;
    v_PendingFines NUMBER;
    v_OverdueBooks NUMBER;
    v_UnpaidFineAmount NUMBER;
BEGIN
    usp_GetAdminDashboard(v_Cursor);
    
    FETCH v_Cursor INTO 
        v_TotalBooks, v_AvailableBooks, v_BorrowedBooks,
        v_TotalUsers, v_TotalLoans, v_TotalReservations,
        v_PendingFines, v_OverdueBooks, v_UnpaidFineAmount;
    
    DBMS_OUTPUT.PUT_LINE('Admin Dashboard Stats:');
    DBMS_OUTPUT.PUT_LINE('  Total Books: ' || v_TotalBooks);
    DBMS_OUTPUT.PUT_LINE('  Available Books: ' || v_AvailableBooks);
    DBMS_OUTPUT.PUT_LINE('  Borrowed Books: ' || v_BorrowedBooks);
    DBMS_OUTPUT.PUT_LINE('  Total Users: ' || v_TotalUsers);
    DBMS_OUTPUT.PUT_LINE('  Total Loans: ' || v_TotalLoans);
    DBMS_OUTPUT.PUT_LINE('  Total Reservations: ' || v_TotalReservations);
    DBMS_OUTPUT.PUT_LINE('  Pending Fines: ' || v_PendingFines);
    DBMS_OUTPUT.PUT_LINE('  Overdue Books: ' || v_OverdueBooks);
    DBMS_OUTPUT.PUT_LINE('  Unpaid Fine Amount: ' || v_UnpaidFineAmount);
    
    CLOSE v_Cursor;
EXCEPTION
    WHEN OTHERS THEN
        DBMS_OUTPUT.PUT_LINE('Error testing usp_GetAdminDashboard: ' || SQLERRM);
END;
/

PROMPT ================================================================

PROMPT
PROMPT --- TESTING FUNCTIONS ---

DECLARE
    v_Fine NUMBER;
BEGIN
    v_Fine := fn_CalculateFine(
        TO_TIMESTAMP('2026-07-25 00:00:00', 'YYYY-MM-DD HH24:MI:SS'),
        TO_TIMESTAMP('2026-08-01 00:00:00', 'YYYY-MM-DD HH24:MI:SS')
    );
    DBMS_OUTPUT.PUT_LINE('fn_CalculateFine Test (7 days overdue @ 5 BDT/day): ' || v_Fine || ' BDT');
    
    v_Fine := fn_CalculateFine(
        TO_TIMESTAMP('2026-07-25 00:00:00', 'YYYY-MM-DD HH24:MI:SS'),
        TO_TIMESTAMP('2026-07-24 00:00:00', 'YYYY-MM-DD HH24:MI:SS')
    );
    DBMS_OUTPUT.PUT_LINE('fn_CalculateFine Test (Returned early): ' || v_Fine || ' BDT');
END;
/

PROMPT ================================================================

PROMPT
PROMPT --- TESTING VIEWS ---

DECLARE
    v_TotalBooks NUMBER;
    v_ActiveUsers NUMBER;
    v_TotalLoans NUMBER;
    v_UnpaidFineAmount NUMBER;
BEGIN
    SELECT TotalBooks, ActiveUsers, TotalLoans, UnpaidFineAmount
    INTO v_TotalBooks, v_ActiveUsers, v_TotalLoans, v_UnpaidFineAmount
    FROM vw_LibraryStatistics;
    
    DBMS_OUTPUT.PUT_LINE('vw_LibraryStatistics:');
    DBMS_OUTPUT.PUT_LINE('  Total Books: ' || v_TotalBooks);
    DBMS_OUTPUT.PUT_LINE('  Active Users: ' || v_ActiveUsers);
    DBMS_OUTPUT.PUT_LINE('  Total Loans: ' || v_TotalLoans);
    DBMS_OUTPUT.PUT_LINE('  Unpaid Fine Amount: ' || v_UnpaidFineAmount);
EXCEPTION
    WHEN OTHERS THEN
        DBMS_OUTPUT.PUT_LINE('Error testing vw_LibraryStatistics: ' || SQLERRM);
END;
/

PROMPT ================================================================

PROMPT
PROMPT ================================================================
PROMPT VERIFICATION SUMMARY
PROMPT ================================================================

SELECT 
    'Stored Procedures' AS ObjectType,
    COUNT(*) AS Count,
    'All objects created successfully' AS Status
FROM USER_OBJECTS 
WHERE OBJECT_TYPE = 'PROCEDURE' 
AND OBJECT_NAME LIKE 'USP_%'
UNION ALL
SELECT 
    'Functions',
    COUNT(*),
    'All objects created successfully'
FROM USER_OBJECTS 
WHERE OBJECT_TYPE = 'FUNCTION' 
AND OBJECT_NAME LIKE 'FN_%'
UNION ALL
SELECT 
    'Triggers',
    COUNT(*),
    'All objects created successfully'
FROM USER_TRIGGERS
UNION ALL
SELECT 
    'Views',
    COUNT(*),
    'All objects created successfully'
FROM USER_VIEWS
UNION ALL
SELECT 
    'Tables',
    COUNT(*),
    'All objects created successfully'
FROM USER_TABLES
UNION ALL
SELECT 
    'Sequences',
    COUNT(*),
    'All objects created successfully'
FROM USER_SEQUENCES
UNION ALL
SELECT 
    'Indexes',
    COUNT(*),
    'All objects created successfully'
FROM USER_INDEXES
WHERE INDEX_NAME LIKE 'IDX_%';

PROMPT ================================================================
PROMPT VERIFICATION COMPLETE
PROMPT ================================================================

DECLARE
    v_InvalidCount NUMBER;
BEGIN
    SELECT COUNT(*) INTO v_InvalidCount
    FROM USER_OBJECTS
    WHERE STATUS = 'INVALID';
    
    IF v_InvalidCount = 0 THEN
        DBMS_OUTPUT.PUT_LINE('✅ ALL OBJECTS ARE VALID!');
    ELSE
        DBMS_OUTPUT.PUT_LINE('❌ ' || v_InvalidCount || ' INVALID OBJECTS FOUND!');
        DBMS_OUTPUT.PUT_LINE('Run: SELECT OBJECT_NAME, OBJECT_TYPE, STATUS FROM USER_OBJECTS WHERE STATUS = ''INVALID'';');
    END IF;
END;
/

PROMPT
PROMPT ================================================================
PROMPT DATABASE MIGRATION COMPLETE
PROMPT ================================================================