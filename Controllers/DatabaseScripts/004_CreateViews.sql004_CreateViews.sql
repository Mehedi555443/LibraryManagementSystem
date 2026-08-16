-- ================================================================
-- DATABASE: LibraryManagementSystem
-- SCRIPT: 004_CreateViews.sql
-- PURPOSE: All database views for reporting and simplified queries
-- ================================================================

SET SERVEROUTPUT ON;

CREATE OR REPLACE VIEW vw_ActiveLoans AS
SELECT 
    l.loanid,
    l.userid,
    u.name AS MemberName,
    u.universityid,
    u.email AS MemberEmail,
    l.bookid,
    b.title AS BookTitle,
    b.isbn,
    a.authorname,
    l.issuedby,
    issuer.name AS IssuedByName,
    l.issuedate,
    l.duedate,
    CASE 
        WHEN l.duedate < CURRENT_TIMESTAMP THEN 'Overdue'
        ELSE 'On Time'
    END AS PaymentStatus,
    CEIL(EXTRACT(DAY FROM (CURRENT_TIMESTAMP - l.duedate))) AS DaysOverdue,
    l.borrowtype
FROM loans l
JOIN users u ON l.userid = u.userid
JOIN books b ON l.bookid = b.bookid
LEFT JOIN authors a ON b.authorid = a.authorid
LEFT JOIN users issuer ON l.issuedby = issuer.userid
WHERE l.status = 'Borrowed';

COMMENT ON TABLE vw_ActiveLoans IS 'All currently active loans with member and book details';

CREATE OR REPLACE VIEW vw_MemberSummary AS
SELECT 
    u.userid,
    u.universityid,
    u.name,
    u.email,
    u.phone,
    r.rolename AS UserRole,
    d.departmentname AS Department,
    u.isactive,
    u.createdat AS MemberSince,
    COUNT(DISTINCT l.loanid) AS TotalLoans,
    COUNT(DISTINCT CASE WHEN l.status = 'Borrowed' THEN l.loanid END) AS ActiveLoans,
    COUNT(DISTINCT CASE WHEN l.status = 'Returned' THEN l.loanid END) AS ReturnedLoans,
    CASE 
        WHEN COUNT(DISTINCT CASE WHEN l.status = 'Borrowed' AND l.duedate < CURRENT_TIMESTAMP THEN l.loanid END) > 0 
        THEN 'Has Overdue'
        ELSE 'No Overdue'
    END AS OverdueStatus,
    COUNT(DISTINCT rsv.reservationid) AS TotalReservations,
    COUNT(DISTINCT CASE WHEN rsv.status = 'Pending' THEN rsv.reservationid END) AS PendingReservations,
    COUNT(DISTINCT CASE WHEN rsv.status = 'Ready' THEN rsv.reservationid END) AS ReadyReservations,
    COUNT(DISTINCT CASE WHEN rsv.status = 'Claimed' THEN rsv.reservationid END) AS ClaimedReservations,
    NVL(SUM(f.amount), 0) AS TotalFines,
    NVL(SUM(CASE WHEN f.ispaid = 0 THEN f.amount END), 0) AS UnpaidFines,
    CASE 
        WHEN NVL(SUM(CASE WHEN f.ispaid = 0 THEN f.amount END), 0) > 0 
        THEN 'Has Unpaid Fines'
        ELSE 'No Unpaid Fines'
    END AS FineStatus,
    CASE 
        WHEN u.isactive = 0 THEN 'Inactive'
        WHEN NVL(SUM(CASE WHEN f.ispaid = 0 THEN f.amount END), 0) > 0 THEN 'Restricted'
        WHEN COUNT(DISTINCT CASE WHEN l.status = 'Borrowed' AND l.duedate < CURRENT_TIMESTAMP THEN l.loanid END) > 0 
        THEN 'Has Overdue'
        ELSE 'Active'
    END AS MemberStatus
FROM users u
LEFT JOIN roles r ON u.roleid = r.roleid
LEFT JOIN departments d ON u.departmentid = d.departmentid
LEFT JOIN loans l ON u.userid = l.userid
LEFT JOIN reservations rsv ON u.userid = rsv.userid
LEFT JOIN fines f ON l.loanid = f.loanid
GROUP BY 
    u.userid, u.universityid, u.name, u.email, u.phone,
    r.rolename, d.departmentname, u.isactive, u.createdat;

COMMENT ON TABLE vw_MemberSummary IS 'Comprehensive summary of each member''s library activity';

CREATE OR REPLACE VIEW vw_BookAvailability AS
SELECT 
    b.bookid,
    b.title,
    b.isbn,
    a.authorname,
    c.categoryname,
    b.totalcopies,
    b.availablecopies,
    (b.totalcopies - b.availablecopies) AS BorrowedCopies,
    b.shelflocation,
    b.status AS BookStatus,
    CASE 
        WHEN b.availablecopies > 0 THEN 'Available'
        WHEN b.availablecopies = 0 AND b.totalcopies > 0 THEN 'All Borrowed'
        ELSE 'Unavailable'
    END AS AvailabilityStatus,
    (SELECT COUNT(*) FROM loans WHERE bookid = b.bookid AND status = 'Borrowed') AS ActiveLoans,
    (SELECT COUNT(*) FROM reservations WHERE bookid = b.bookid AND status = 'Ready') AS ReadyReservations,
    (SELECT COUNT(*) FROM reservations WHERE bookid = b.bookid AND status = 'Pending') AS PendingReservations,
    b.createdat AS AddedDate,
    b.updatedat AS LastUpdated
FROM books b
LEFT JOIN authors a ON b.authorid = a.authorid
LEFT JOIN categories c ON b.categoryid = c.categoryid;

COMMENT ON TABLE vw_BookAvailability IS 'Book availability with loan and reservation counts';

CREATE OR REPLACE VIEW vw_OverdueLoans AS
SELECT 
    l.loanid,
    u.name AS MemberName,
    u.universityid,
    u.email AS MemberEmail,
    u.phone AS MemberPhone,
    b.title AS BookTitle,
    b.isbn,
    a.authorname,
    l.issuedate,
    l.duedate,
    CEIL(EXTRACT(DAY FROM (CURRENT_TIMESTAMP - l.duedate))) AS DaysOverdue,
    fn_CalculateFine(l.duedate, CURRENT_TIMESTAMP) AS EstimatedFine,
    CASE 
        WHEN f.fineid IS NOT NULL THEN f.amount
        ELSE NULL
    END AS ActualFine,
    f.ispaid AS FinePaid,
    l.issuedby,
    issuer.name AS IssuedByName,
    CASE 
        WHEN f.fineid IS NOT NULL AND f.ispaid = 0 THEN 'Fine Generated'
        WHEN f.fineid IS NOT NULL AND f.ispaid = 1 THEN 'Fine Paid'
        ELSE 'No Fine'
    END AS FineStatus
FROM loans l
JOIN users u ON l.userid = u.userid
JOIN books b ON l.bookid = b.bookid
LEFT JOIN authors a ON b.authorid = a.authorid
LEFT JOIN users issuer ON l.issuedby = issuer.userid
LEFT JOIN fines f ON l.loanid = f.loanid
WHERE l.status = 'Borrowed' 
  AND l.duedate < CURRENT_TIMESTAMP
ORDER BY DaysOverdue DESC;

COMMENT ON TABLE vw_OverdueLoans IS 'All overdue loans with fine calculations';

CREATE OR REPLACE VIEW vw_ReservationStatus AS
SELECT 
    r.reservationid,
    r.userid,
    u.name AS MemberName,
    u.universityid,
    u.email AS MemberEmail,
    r.bookid,
    b.title AS BookTitle,
    b.isbn,
    a.authorname,
    r.reservationdate,
    r.expirydate,
    r.status,
    CASE 
        WHEN r.status = 'Pending' THEN 
            CASE 
                WHEN (SELECT COUNT(*) FROM loans WHERE bookid = r.bookid AND status = 'Returned' 
                      AND returndate > r.reservationdate) > 0 THEN 'Book Returned - Ready to Claim'
                ELSE 'Waiting for Book Return'
            END
        WHEN r.status = 'Ready' THEN 
            CASE 
                WHEN r.expirydate IS NOT NULL AND r.expirydate < CURRENT_TIMESTAMP THEN 'Expired'
                ELSE 'Ready to Claim'
            END
        WHEN r.status = 'Claimed' THEN 'Claimed - Book Issued'
        WHEN r.status = 'Expired' THEN 'Expired (24h window passed)'
        WHEN r.status = 'Cancelled' THEN 'Cancelled by User'
        ELSE r.status
    END AS StatusDescription,
    CASE 
        WHEN r.status = 'Ready' AND (r.expirydate IS NULL OR r.expirydate >= CURRENT_TIMESTAMP) 
        THEN 'Available to Claim'
        WHEN r.status = 'Pending' THEN 'Waiting'
        ELSE 'No Action'
    END AS ActionStatus,
    r.createdat,
    r.updatedat
FROM reservations r
JOIN users u ON r.userid = u.userid
JOIN books b ON r.bookid = b.bookid
LEFT JOIN authors a ON b.authorid = a.authorid
ORDER BY 
    CASE r.status
        WHEN 'Ready' THEN 1
        WHEN 'Pending' THEN 2
        WHEN 'Claimed' THEN 3
        ELSE 4
    END,
    r.reservationdate DESC;

COMMENT ON TABLE vw_ReservationStatus IS 'Comprehensive reservation status with user and book details';

CREATE OR REPLACE VIEW vw_DailyTransactionSummary AS
SELECT 
    TRUNC(l.issuedate) AS LoanDate,
    COUNT(CASE WHEN l.status = 'Borrowed' THEN 1 END) AS ActiveLoans,
    COUNT(CASE WHEN l.status = 'Returned' THEN 1 END) AS ReturnedLoans,
    COUNT(l.loanid) AS TotalTransactions,
    COUNT(DISTINCT l.userid) AS UniqueUsers,
    COUNT(DISTINCT l.bookid) AS UniqueBooks,
    NVL(SUM(f.amount), 0) AS DailyFineAmount,
    COUNT(DISTINCT f.fineid) AS FinesGenerated
FROM loans l
LEFT JOIN fines f ON l.loanid = f.loanid
GROUP BY TRUNC(l.issuedate)
ORDER BY TRUNC(l.issuedate) DESC;

COMMENT ON TABLE vw_DailyTransactionSummary IS 'Daily summary of loans, returns, and fines';

CREATE OR REPLACE VIEW vw_CategoryPopularity AS
SELECT 
    c.categoryid,
    c.categoryname,
    COUNT(DISTINCT b.bookid) AS TotalBooks,
    COUNT(DISTINCT l.loanid) AS TotalLoans,
    COUNT(DISTINCT CASE WHEN l.status = 'Borrowed' THEN l.loanid END) AS ActiveLoans,
    NVL(SUM(f.amount), 0) AS TotalFines,
    ROUND(AVG(b.availablecopies), 2) AS AvgAvailableCopies,
    CASE 
        WHEN COUNT(DISTINCT l.loanid) > 0 THEN 
            ROUND(COUNT(DISTINCT l.loanid) / COUNT(DISTINCT b.bookid), 2)
        ELSE 0
    END AS LoansPerBook,
    RANK() OVER (ORDER BY COUNT(DISTINCT l.loanid) DESC) AS PopularityRank
FROM categories c
LEFT JOIN books b ON c.categoryid = b.categoryid
LEFT JOIN loans l ON b.bookid = l.bookid
LEFT JOIN fines f ON l.loanid = f.loanid
GROUP BY c.categoryid, c.categoryname
ORDER BY PopularityRank;

COMMENT ON TABLE vw_CategoryPopularity IS 'Category popularity based on loan activity';

CREATE OR REPLACE VIEW vw_AuthorProductivity AS
SELECT 
    a.authorid,
    a.authorname,
    COUNT(DISTINCT b.bookid) AS TotalBooks,
    COUNT(DISTINCT l.loanid) AS TotalLoans,
    COUNT(DISTINCT CASE WHEN l.status = 'Borrowed' THEN l.loanid END) AS ActiveLoans,
    NVL(SUM(f.amount), 0) AS TotalFines,
    ROUND(AVG(b.availablecopies), 2) AS AvgAvailableCopies,
    RANK() OVER (ORDER BY COUNT(DISTINCT l.loanid) DESC) AS PopularityRank
FROM authors a
LEFT JOIN books b ON a.authorid = a.authorid
LEFT JOIN loans l ON b.bookid = b.bookid
LEFT JOIN fines f ON l.loanid = f.loanid
GROUP BY a.authorid, a.authorname
ORDER BY PopularityRank;

COMMENT ON TABLE vw_AuthorProductivity IS 'Author productivity based on book loans';

CREATE OR REPLACE VIEW vw_LibraryStatistics AS
SELECT
    (SELECT COUNT(*) FROM books) AS TotalBooks,
    (SELECT NVL(SUM(availablecopies), 0) FROM books) AS TotalAvailableCopies,
    (SELECT NVL(SUM(totalcopies), 0) FROM books) AS TotalBookCopies,
    (SELECT COUNT(*) FROM users WHERE isactive = 1) AS ActiveUsers,
    (SELECT COUNT(*) FROM users) AS TotalUsers,
    (SELECT COUNT(*) FROM loans) AS TotalLoans,
    (SELECT COUNT(*) FROM loans WHERE status = 'Borrowed') AS ActiveLoans,
    (SELECT COUNT(*) FROM loans WHERE status = 'Returned') AS CompletedLoans,
    (SELECT COUNT(*) FROM loans WHERE status = 'Borrowed' AND duedate < CURRENT_TIMESTAMP) AS OverdueLoans,
    (SELECT COUNT(*) FROM reservations WHERE status = 'Pending') AS PendingReservations,
    (SELECT COUNT(*) FROM reservations WHERE status = 'Ready') AS ReadyReservations,
    (SELECT COUNT(*) FROM reservations WHERE status = 'Claimed') AS ClaimedReservations,
    (SELECT COUNT(*) FROM fines WHERE ispaid = 0) AS UnpaidFines,
    (SELECT COUNT(*) FROM fines) AS TotalFines,
    (SELECT NVL(SUM(amount), 0) FROM fines WHERE ispaid = 0) AS UnpaidFineAmount,
    (SELECT NVL(SUM(amount), 0) FROM fines) AS TotalFineAmount,
    (SELECT COUNT(*) FROM authors) AS TotalAuthors,
    (SELECT COUNT(*) FROM categories) AS TotalCategories,
    (SELECT COUNT(*) FROM departments) AS TotalDepartments,
    CURRENT_DATE AS ReportDate,
    TO_CHAR(CURRENT_DATE, 'Day') AS ReportDay,
    TO_CHAR(CURRENT_DATE, 'Month') AS ReportMonth,
    TO_CHAR(CURRENT_DATE, 'YYYY') AS ReportYear
FROM DUAL;

COMMENT ON TABLE vw_LibraryStatistics IS 'Overall library statistics and metrics';

CREATE OR REPLACE VIEW vw_UserActivity AS
SELECT 
    u.userid,
    u.name,
    u.universityid,
    u.email,
    COUNT(DISTINCT l.loanid) AS TotalLoans,
    COUNT(DISTINCT CASE WHEN l.status = 'Borrowed' THEN l.loanid END) AS ActiveLoans,
    COUNT(DISTINCT CASE WHEN l.status = 'Returned' THEN l.loanid END) AS ReturnedLoans,
    COUNT(DISTINCT r.reservationid) AS TotalReservations,
    COUNT(DISTINCT CASE WHEN r.status = 'Pending' THEN r.reservationid END) AS PendingReservations,
    COUNT(DISTINCT CASE WHEN r.status = 'Ready' THEN r.reservationid END) AS ReadyReservations,
    NVL(SUM(f.amount), 0) AS TotalFines,
    NVL(SUM(CASE WHEN f.ispaid = 0 THEN f.amount END), 0) AS UnpaidFines,
    CASE 
        WHEN COUNT(DISTINCT l.loanid) = 0 AND COUNT(DISTINCT r.reservationid) = 0 THEN 'Inactive'
        WHEN COUNT(DISTINCT CASE WHEN l.status = 'Borrowed' THEN l.loanid END) > 0 THEN 'Active Borrower'
        WHEN COUNT(DISTINCT CASE WHEN r.status = 'Pending' OR r.status = 'Ready' THEN r.reservationid END) > 0 THEN 'Has Reservations'
        ELSE 'Active'
    END AS ActivityStatus,
    MAX(l.issuedate) AS LastLoanDate,
    MAX(r.reservationdate) AS LastReservationDate,
    u.createdat AS MemberSince
FROM users u
LEFT JOIN loans l ON u.userid = l.userid
LEFT JOIN reservations r ON u.userid = r.userid
LEFT JOIN fines f ON l.loanid = f.loanid
WHERE u.isactive = 1
GROUP BY u.userid, u.name, u.universityid, u.email, u.createdat
ORDER BY TotalLoans DESC, TotalReservations DESC;

COMMENT ON TABLE vw_UserActivity IS 'User activity and engagement metrics';

SELECT VIEW_NAME FROM USER_VIEWS ORDER BY VIEW_NAME;

SELECT COUNT(*) AS TotalViews FROM USER_VIEWS;

PROMPT ================================================================
PROMPT All views created successfully!
PROMPT Total views: 10
PROMPT ================================================================