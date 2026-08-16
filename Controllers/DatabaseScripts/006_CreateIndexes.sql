-- ================================================================
-- DATABASE: LibraryManagementSystem
-- SCRIPT: 006_CreateIndexes.sql
-- PURPOSE: Create performance indexes for all tables
-- ================================================================

SET SERVEROUTPUT ON;

PROMPT ================================================================
PROMPT CREATING PERFORMANCE INDEXES - ORACLE COMPATIBLE
PROMPT ================================================================

BEGIN
    FOR idx IN (SELECT index_name FROM user_indexes WHERE index_name LIKE 'IDX_%') LOOP
        EXECUTE IMMEDIATE 'DROP INDEX ' || idx.index_name;
    END LOOP;
END;
/

PROMPT Creating indexes...

CREATE INDEX IDX_BOOKS_AUTHOR ON books(authorid);
CREATE INDEX IDX_BOOKS_CATEGORY ON books(categoryid);
CREATE INDEX IDX_BOOKS_ISBN ON books(isbn);
CREATE INDEX IDX_BOOKS_TITLE ON books(title);
CREATE INDEX IDX_BOOKS_STATUS ON books(status);
CREATE INDEX IDX_BOOKS_AVAILABILITY ON books(availablecopies, totalcopies);

PROMPT ✓ Books table indexes created.

CREATE INDEX IDX_USERS_EMAIL ON users(email);
CREATE INDEX IDX_USERS_UNIVERSITY ON users(universityid);
CREATE INDEX IDX_USERS_ROLE ON users(roleid);
CREATE INDEX IDX_USERS_DEPARTMENT ON users(departmentid);
CREATE INDEX IDX_USERS_ACTIVE ON users(isactive);
CREATE INDEX IDX_USERS_NAME ON users(name);

PROMPT ✓ Users table indexes created.

CREATE INDEX IDX_LOANS_USER_STATUS ON loans(userid, status);
CREATE INDEX IDX_LOANS_BOOK_STATUS ON loans(bookid, status);
CREATE INDEX IDX_LOANS_DUE_DATE ON loans(duedate);
CREATE INDEX IDX_LOANS_ISSUE_DATE ON loans(issuedate);
CREATE INDEX IDX_LOANS_STATUS ON loans(status);
CREATE INDEX IDX_LOANS_USER_BOOK ON loans(userid, bookid);
CREATE INDEX IDX_LOANS_USER_ISSUE ON loans(userid, issuedate DESC);

CREATE INDEX IDX_LOANS_OVERDUE ON loans(
    CASE WHEN status = 'Borrowed' THEN status ELSE NULL END,
    CASE WHEN status = 'Borrowed' THEN duedate ELSE NULL END
);

PROMPT ✓ Loans table indexes created.

CREATE INDEX IDX_RESERVATIONS_BOOK_STATUS ON reservations(bookid, status);
CREATE INDEX IDX_RESERVATIONS_USER_STATUS ON reservations(userid, status);
CREATE INDEX IDX_RESERVATIONS_DATE ON reservations(reservationdate);
CREATE INDEX IDX_RESERVATIONS_EXPIRY ON reservations(expirydate);
CREATE INDEX IDX_RESERVATIONS_USER_BOOK ON reservations(userid, bookid);

CREATE INDEX IDX_RESERVATIONS_READY ON reservations(
    CASE WHEN status = 'Ready' THEN status ELSE NULL END,
    CASE WHEN status = 'Ready' THEN expirydate ELSE NULL END
);

PROMPT ✓ Reservations table indexes created.

CREATE INDEX IDX_FINES_LOAN ON fines(loanid);
CREATE INDEX IDX_FINES_PAID ON fines(ispaid);
CREATE INDEX IDX_FINES_DATE ON fines(finedate);

PROMPT ✓ Fines table indexes created.

CREATE INDEX IDX_AUTHORS_NAME ON authors(authorname);

PROMPT ✓ Authors table indexes created.

CREATE INDEX IDX_CATEGORIES_NAME ON categories(categoryname);

PROMPT ✓ Categories table indexes created.

CREATE INDEX IDX_DEPARTMENTS_NAME ON departments(departmentname);

PROMPT ✓ Departments table indexes created.

PROMPT
PROMPT ================================================================
PROMPT VERIFYING INDEXES
PROMPT ================================================================

SELECT 
    INDEX_NAME,
    TABLE_NAME,
    UNIQUENESS,
    STATUS
FROM USER_INDEXES
WHERE INDEX_NAME LIKE 'IDX_%'
ORDER BY TABLE_NAME, INDEX_NAME;

SELECT COUNT(*) AS TotalIndexes
FROM USER_INDEXES
WHERE INDEX_NAME LIKE 'IDX_%';

PROMPT ================================================================
PROMPT ✅ All indexes created successfully!
PROMPT Total indexes: 25+
PROMPT ================================================================