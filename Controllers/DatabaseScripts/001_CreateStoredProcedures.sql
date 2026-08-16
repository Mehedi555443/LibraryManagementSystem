-- ================================================================
-- DATABASE: LibraryManagementSystem
-- SCRIPT: 001_CreateStoredProcedures.sql
-- PURPOSE: All stored procedures for library operations
-- ================================================================

SET SERVEROUTPUT ON;
ALTER SESSION SET NLS_DATE_FORMAT = 'YYYY-MM-DD HH24:MI:SS';

-- ================================================================
-- 1. PROCEDURE: Borrow Book
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_BorrowBook(
    p_UserId        IN  NUMBER,
    p_BookId        IN  NUMBER,
    p_IssuedBy      IN  NUMBER,
    p_DueDate       IN  TIMESTAMP,
    p_Result        OUT VARCHAR2,
    p_Message       OUT VARCHAR2
)
IS
    v_AvailableCopies   NUMBER;
    v_ActiveLoans       NUMBER;
    v_MaxBooksPerUser   NUMBER;
    v_AlreadyBorrowed   NUMBER;
    v_ReservationId     NUMBER;
    v_HasReadyReserve   NUMBER := 0;
BEGIN
    p_Result := 'FAILED';
    p_Message := '';

    SELECT COUNT(*) INTO v_AvailableCopies
    FROM books
    WHERE bookid = p_BookId;
    
    IF v_AvailableCopies = 0 THEN
        p_Message := 'Book not found.';
        RETURN;
    END IF;

    SELECT COUNT(*) INTO v_ActiveLoans
    FROM users
    WHERE userid = p_UserId AND isactive = 1;
    
    IF v_ActiveLoans = 0 THEN
        p_Message := 'User not found or inactive.';
        RETURN;
    END IF;

    SELECT NVL(maxbooksperuser, 3) INTO v_MaxBooksPerUser
    FROM librarysettings
    WHERE id = 1;

    SELECT COUNT(*) INTO v_ActiveLoans
    FROM loans
    WHERE userid = p_UserId AND status = 'Borrowed';

    IF v_ActiveLoans >= v_MaxBooksPerUser THEN
        p_Message := 'Maximum loan limit (' || v_MaxBooksPerUser || ' books) reached.';
        RETURN;
    END IF;

    SELECT COUNT(*) INTO v_AlreadyBorrowed
    FROM loans
    WHERE userid = p_UserId AND bookid = p_BookId AND status = 'Borrowed';

    IF v_AlreadyBorrowed > 0 THEN
        p_Message := 'User already has this book on loan.';
        RETURN;
    END IF;

    SELECT COUNT(*) INTO v_HasReadyReserve
    FROM reservations
    WHERE userid = p_UserId AND bookid = p_BookId AND status = 'Ready';

    IF v_HasReadyReserve = 0 THEN
        SELECT availablecopies INTO v_AvailableCopies
        FROM books
        WHERE bookid = p_BookId;

        IF v_AvailableCopies <= 0 THEN
            p_Message := 'No copies available. Create a reservation first.';
            RETURN;
        END IF;
    END IF;

    BEGIN
        IF v_HasReadyReserve > 0 THEN
            UPDATE reservations
            SET status = 'Claimed',
                updatedat = CURRENT_TIMESTAMP
            WHERE userid = p_UserId AND bookid = p_BookId AND status = 'Ready'
            RETURNING reservationid INTO v_ReservationId;
        ELSE
            UPDATE books
            SET availablecopies = availablecopies - 1,
                updatedat = CURRENT_TIMESTAMP
            WHERE bookid = p_BookId;
        END IF;

        INSERT INTO loans (
            userid,
            bookid,
            issuedby,
            borrowtype,
            issuedate,
            duedate,
            status,
            createdat
        ) VALUES (
            p_UserId,
            p_BookId,
            p_IssuedBy,
            'Normal',
            CURRENT_TIMESTAMP,
            p_DueDate,
            'Borrowed',
            CURRENT_TIMESTAMP
        );

        IF v_HasReadyReserve = 0 THEN
            UPDATE books
            SET status = 'Borrowed'
            WHERE bookid = p_BookId AND availablecopies = 0;
        END IF;

        p_Result := 'SUCCESS';
        p_Message := 'Book borrowed successfully.';
        
        COMMIT;
    EXCEPTION
        WHEN OTHERS THEN
            ROLLBACK;
            p_Result := 'FAILED';
            p_Message := 'Error: ' || SQLERRM;
    END;
END usp_BorrowBook;
/

-- ================================================================
-- 2. PROCEDURE: Return Book
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_ReturnBook(
    p_LoanId        IN  NUMBER,
    p_ReturnedBy    IN  NUMBER,
    p_FineAmount    OUT NUMBER,
    p_Result        OUT VARCHAR2,
    p_Message       OUT VARCHAR2
)
IS
    v_BookId            NUMBER;
    v_UserId            NUMBER;
    v_DueDate           TIMESTAMP;
    v_ReturnDate        TIMESTAMP := CURRENT_TIMESTAMP;
    v_FinePerDay        NUMBER;
    v_DaysOverdue       NUMBER;
    v_HasPendingReserve NUMBER := 0;
    v_ReservationId     NUMBER;
BEGIN
    p_FineAmount := 0;
    p_Result := 'FAILED';
    p_Message := '';

    SELECT userid, bookid, duedate
    INTO v_UserId, v_BookId, v_DueDate
    FROM loans
    WHERE loanid = p_LoanId AND status = 'Borrowed';

    IF v_BookId IS NULL THEN
        p_Message := 'Loan not found or already returned.';
        RETURN;
    END IF;

    BEGIN
        UPDATE loans
        SET status = 'Returned',
            returndate = v_ReturnDate,
            returnedby = p_ReturnedBy,
            updatedat = CURRENT_TIMESTAMP
        WHERE loanid = p_LoanId;

        IF v_ReturnDate > v_DueDate THEN
            SELECT NVL(fineperday, 5.00) INTO v_FinePerDay
            FROM librarysettings
            WHERE id = 1;

            v_DaysOverdue := CEIL(EXTRACT(DAY FROM (v_ReturnDate - v_DueDate)));
            
            IF v_DaysOverdue > 0 THEN
                p_FineAmount := v_DaysOverdue * v_FinePerDay;
                
                INSERT INTO fines (
                    loanid,
                    amount,
                    finedate,
                    ispaid,
                    remarks
                ) VALUES (
                    p_LoanId,
                    p_FineAmount,
                    v_ReturnDate,
                    0,
                    'Overdue by ' || v_DaysOverdue || ' days at ' || 
                    v_FinePerDay || ' BDT/day.'
                );
            END IF;
        END IF;

        SELECT COUNT(*) INTO v_HasPendingReserve
        FROM reservations
        WHERE bookid = v_BookId AND status = 'Pending'
        ORDER BY reservationdate
        FETCH FIRST 1 ROW ONLY;

        IF v_HasPendingReserve > 0 THEN
            UPDATE reservations
            SET status = 'Ready',
                expirydate = CURRENT_TIMESTAMP + INTERVAL '24' HOUR,
                updatedat = CURRENT_TIMESTAMP
            WHERE reservationid = (
                SELECT reservationid
                FROM reservations
                WHERE bookid = v_BookId AND status = 'Pending'
                ORDER BY reservationdate
                FETCH FIRST 1 ROW ONLY
            )
            RETURNING reservationid INTO v_ReservationId;

            p_Message := 'Book returned. Reservation #' || v_ReservationId || ' is now ready.';
        ELSE
            UPDATE books
            SET availablecopies = availablecopies + 1,
                status = 'Available',
                updatedat = CURRENT_TIMESTAMP
            WHERE bookid = v_BookId;
            
            p_Message := 'Book returned successfully.';
        END IF;

        p_Result := 'SUCCESS';
        IF p_FineAmount > 0 THEN
            p_Message := p_Message || ' Fine of ' || p_FineAmount || ' BDT generated.';
        END IF;

        COMMIT;
    EXCEPTION
        WHEN OTHERS THEN
            ROLLBACK;
            p_Result := 'FAILED';
            p_Message := 'Error: ' || SQLERRM;
    END;
END usp_ReturnBook;
/

-- ================================================================
-- 3. PROCEDURE: Create Reservation
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_CreateReservation(
    p_UserId        IN  NUMBER,
    p_BookId        IN  NUMBER,
    p_Result        OUT VARCHAR2,
    p_Message       OUT VARCHAR2
)
IS
    v_AvailableCopies   NUMBER;
    v_AlreadyBorrowed   NUMBER;
    v_AlreadyReserved   NUMBER;
BEGIN
    p_Result := 'FAILED';
    p_Message := '';

    SELECT COUNT(*) INTO v_AvailableCopies
    FROM books
    WHERE bookid = p_BookId;
    
    IF v_AvailableCopies = 0 THEN
        p_Message := 'Book not found.';
        RETURN;
    END IF;

    SELECT availablecopies INTO v_AvailableCopies
    FROM books
    WHERE bookid = p_BookId;

    IF v_AvailableCopies > 0 THEN
        p_Message := 'Book is available. Use borrow instead of reservation.';
        RETURN;
    END IF;

    SELECT COUNT(*) INTO v_AlreadyBorrowed
    FROM loans
    WHERE userid = p_UserId AND bookid = p_BookId AND status = 'Borrowed';

    IF v_AlreadyBorrowed > 0 THEN
        p_Message := 'User already has this book on loan.';
        RETURN;
    END IF;

    SELECT COUNT(*) INTO v_AlreadyReserved
    FROM reservations
    WHERE userid = p_UserId AND bookid = p_BookId 
      AND status IN ('Pending', 'Ready');

    IF v_AlreadyReserved > 0 THEN
        p_Message := 'User already has an active reservation for this book.';
        RETURN;
    END IF;

    BEGIN
        INSERT INTO reservations (
            userid,
            bookid,
            reservationdate,
            status,
            createdat
        ) VALUES (
            p_UserId,
            p_BookId,
            CURRENT_TIMESTAMP,
            'Pending',
            CURRENT_TIMESTAMP
        );

        p_Result := 'SUCCESS';
        p_Message := 'Reservation created successfully. You will be notified when the book is available.';
        
        COMMIT;
    EXCEPTION
        WHEN OTHERS THEN
            ROLLBACK;
            p_Result := 'FAILED';
            p_Message := 'Error: ' || SQLERRM;
    END;
END usp_CreateReservation;
/

-- ================================================================
-- 4. PROCEDURE: Cancel Reservation
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_CancelReservation(
    p_ReservationId IN  NUMBER,
    p_UserId        IN  NUMBER DEFAULT NULL,
    p_Result        OUT VARCHAR2,
    p_Message       OUT VARCHAR2
)
IS
    v_BookId        NUMBER;
    v_Status        VARCHAR2(20);
    v_UserId        NUMBER;
BEGIN
    p_Result := 'FAILED';
    p_Message := '';

    SELECT bookid, status, userid
    INTO v_BookId, v_Status, v_UserId
    FROM reservations
    WHERE reservationid = p_ReservationId;

    IF v_BookId IS NULL THEN
        p_Message := 'Reservation not found.';
        RETURN;
    END IF;

    IF p_UserId IS NOT NULL THEN
        IF v_UserId != p_UserId THEN
            p_Message := 'You can only cancel your own reservations.';
            RETURN;
        END IF;
    END IF;

    IF v_Status = 'Claimed' THEN
        p_Message := 'Cannot cancel a reservation that has already been claimed.';
        RETURN;
    END IF;

    IF v_Status IN ('Cancelled', 'Expired') THEN
        p_Message := 'Reservation is already closed.';
        RETURN;
    END IF;

    BEGIN
        UPDATE reservations
        SET status = 'Cancelled',
            updatedat = CURRENT_TIMESTAMP
        WHERE reservationid = p_ReservationId;

        IF v_Status = 'Ready' THEN
            UPDATE books
            SET availablecopies = availablecopies + 1,
                status = 'Available',
                updatedat = CURRENT_TIMESTAMP
            WHERE bookid = v_BookId;
            
            p_Message := 'Reservation cancelled and copy freed.';
        ELSE
            p_Message := 'Reservation cancelled successfully.';
        END IF;

        p_Result := 'SUCCESS';
        COMMIT;
    EXCEPTION
        WHEN OTHERS THEN
            ROLLBACK;
            p_Result := 'FAILED';
            p_Message := 'Error: ' || SQLERRM;
    END;
END usp_CancelReservation;
/

-- ================================================================
-- 5. PROCEDURE: Clean Expired Reservations
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_CleanExpiredReservations(
    p_CleanedCount OUT NUMBER
)
IS
    CURSOR expired_cursor IS
        SELECT r.reservationid, r.bookid
        FROM reservations r
        WHERE r.status = 'Ready'
          AND r.expirydate IS NOT NULL
          AND r.expirydate < CURRENT_TIMESTAMP
        FOR UPDATE;
    
    v_Count NUMBER := 0;
BEGIN
    p_CleanedCount := 0;
    
    FOR rec IN expired_cursor LOOP
        BEGIN
            UPDATE reservations
            SET status = 'Expired',
                updatedat = CURRENT_TIMESTAMP
            WHERE CURRENT OF expired_cursor;
            
            UPDATE books
            SET availablecopies = availablecopies + 1,
                status = CASE 
                    WHEN availablecopies + 1 > 0 THEN 'Available'
                    ELSE 'Borrowed'
                END,
                updatedat = CURRENT_TIMESTAMP
            WHERE bookid = rec.bookid;
            
            v_Count := v_Count + 1;
        EXCEPTION
            WHEN OTHERS THEN
                DBMS_OUTPUT.PUT_LINE('Error processing reservation ' || 
                                     rec.reservationid || ': ' || SQLERRM);
        END;
    END LOOP;
    
    p_CleanedCount := v_Count;
    COMMIT;
EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK;
        DBMS_OUTPUT.PUT_LINE('Error in usp_CleanExpiredReservations: ' || SQLERRM);
        p_CleanedCount := 0;
END usp_CleanExpiredReservations;
/

-- ================================================================
-- 6. PROCEDURE: Get Overdue Loans
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_GetOverdueLoans(
    p_Cursor OUT SYS_REFCURSOR
)
IS
BEGIN
    OPEN p_Cursor FOR
        SELECT 
            l.loanid,
            u.name AS MemberName,
            u.universityid,
            b.title AS BookTitle,
            b.isbn,
            l.issuedate,
            l.duedate,
            CEIL(EXTRACT(DAY FROM (CURRENT_TIMESTAMP - l.duedate))) AS DaysOverdue
        FROM loans l
        JOIN users u ON l.userid = u.userid
        JOIN books b ON l.bookid = b.bookid
        WHERE l.status = 'Borrowed'
          AND l.duedate < CURRENT_TIMESTAMP
        ORDER BY DaysOverdue DESC;
END usp_GetOverdueLoans;
/

-- ================================================================
-- 7. PROCEDURE: Get User Dashboard Data
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_GetUserDashboard(
    p_UserId        IN  NUMBER,
    p_LoanCursor    OUT SYS_REFCURSOR,
    p_ReserveCursor OUT SYS_REFCURSOR,
    p_FineCursor    OUT SYS_REFCURSOR,
    p_StatsCursor   OUT SYS_REFCURSOR
)
IS
BEGIN
    OPEN p_LoanCursor FOR
        SELECT 
            l.loanid,
            l.bookid,
            b.title AS BookTitle,
            b.isbn,
            a.authorname,
            l.issuedate,
            l.duedate,
            l.returndate,
            l.status,
            CASE 
                WHEN l.status = 'Borrowed' AND l.duedate < CURRENT_TIMESTAMP 
                THEN 'Overdue'
                ELSE l.status
            END AS DisplayStatus,
            f.fineid,
            f.amount AS FineAmount,
            f.ispaid AS FinePaid
        FROM loans l
        JOIN books b ON l.bookid = b.bookid
        LEFT JOIN authors a ON b.authorid = a.authorid
        LEFT JOIN fines f ON l.loanid = f.loanid
        WHERE l.userid = p_UserId
        ORDER BY l.issuedate DESC;

    OPEN p_ReserveCursor FOR
        SELECT 
            r.reservationid,
            r.bookid,
            b.title AS BookTitle,
            a.authorname,
            r.reservationdate,
            r.expirydate,
            r.status,
            CASE 
                WHEN r.status = 'Ready' AND r.expirydate < CURRENT_TIMESTAMP
                THEN 'Expired'
                ELSE r.status
            END AS DisplayStatus
        FROM reservations r
        JOIN books b ON r.bookid = b.bookid
        LEFT JOIN authors a ON b.authorid = a.authorid
        WHERE r.userid = p_UserId
        ORDER BY r.reservationdate DESC;

    OPEN p_FineCursor FOR
        SELECT 
            f.fineid,
            f.loanid,
            b.title AS BookTitle,
            f.amount,
            f.finedate,
            f.ispaid,
            f.paiddate,
            f.remarks,
            l.duedate,
            l.returndate
        FROM fines f
        JOIN loans l ON f.loanid = l.loanid
        JOIN books b ON l.bookid = b.bookid
        WHERE l.userid = p_UserId
        ORDER BY f.finedate DESC;

    OPEN p_StatsCursor FOR
        SELECT
            (SELECT COUNT(*) FROM loans WHERE userid = p_UserId) AS TotalLoans,
            (SELECT COUNT(*) FROM loans WHERE userid = p_UserId AND status = 'Borrowed') AS ActiveLoans,
            (SELECT COUNT(*) FROM loans WHERE userid = p_UserId AND status = 'Borrowed' AND duedate < CURRENT_TIMESTAMP) AS OverdueLoans,
            (SELECT COUNT(*) FROM reservations WHERE userid = p_UserId AND status IN ('Pending', 'Ready')) AS ActiveReservations,
            (SELECT NVL(SUM(amount), 0) FROM fines f JOIN loans l ON f.loanid = l.loanid WHERE l.userid = p_UserId AND f.ispaid = 0) AS UnpaidFines,
            (SELECT NVL(SUM(amount), 0) FROM fines f JOIN loans l ON f.loanid = l.loanid WHERE l.userid = p_UserId) AS TotalFines
        FROM DUAL;
END usp_GetUserDashboard;
/

-- ================================================================
-- 8. PROCEDURE: Get Admin Dashboard Stats
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_GetAdminDashboard(
    p_StatsCursor OUT SYS_REFCURSOR
)
IS
BEGIN
    OPEN p_StatsCursor FOR
        SELECT
            (SELECT COUNT(*) FROM books) AS TotalBooks,
            (SELECT NVL(SUM(availablecopies), 0) FROM books) AS AvailableBooks,
            (SELECT COUNT(*) FROM loans WHERE status = 'Borrowed') AS BorrowedBooks,
            (SELECT COUNT(*) FROM users WHERE isactive = 1) AS TotalUsers,
            (SELECT COUNT(*) FROM loans) AS TotalLoans,
            (SELECT COUNT(*) FROM reservations) AS TotalReservations,
            (SELECT COUNT(*) FROM fines WHERE ispaid = 0) AS PendingFines,
            (SELECT COUNT(*) FROM loans WHERE status = 'Borrowed' AND duedate < CURRENT_TIMESTAMP) AS OverdueBooks,
            (SELECT NVL(SUM(amount), 0) FROM fines WHERE ispaid = 0) AS UnpaidFineAmount
        FROM DUAL;
END usp_GetAdminDashboard;
/

-- ================================================================
-- 9. PROCEDURE: Get Most Borrowed Books
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_GetMostBorrowedBooks(
    p_Cursor OUT SYS_REFCURSOR,
    p_Limit IN NUMBER DEFAULT 20
)
IS
BEGIN
    OPEN p_Cursor FOR
        SELECT 
            b.bookid,
            b.title,
            b.isbn,
            a.authorname,
            c.categoryname,
            COUNT(l.loanid) AS BorrowCount,
            b.totalcopies,
            b.availablecopies,
            RANK() OVER (ORDER BY COUNT(l.loanid) DESC) AS Rank
        FROM books b
        LEFT JOIN authors a ON b.authorid = a.authorid
        LEFT JOIN categories c ON b.categoryid = c.categoryid
        LEFT JOIN loans l ON b.bookid = l.bookid
        GROUP BY b.bookid, b.title, b.isbn, a.authorname, c.categoryname,
                 b.totalcopies, b.availablecopies
        ORDER BY BorrowCount DESC
        FETCH FIRST p_Limit ROWS ONLY;
END usp_GetMostBorrowedBooks;
/

-- ================================================================
-- 10. PROCEDURE: Get Loan Report
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_GetLoanReport(
    p_Cursor OUT SYS_REFCURSOR,
    p_StartDate IN TIMESTAMP DEFAULT NULL,
    p_EndDate IN TIMESTAMP DEFAULT NULL,
    p_UniversityId IN VARCHAR2 DEFAULT NULL,
    p_Status IN VARCHAR2 DEFAULT NULL
)
IS
BEGIN
    OPEN p_Cursor FOR
        SELECT 
            l.loanid,
            b.title AS BookTitle,
            b.isbn,
            u.name AS MemberName,
            u.universityid,
            issuer.name AS IssuedByName,
            returner.name AS ReturnedByName,
            l.issuedate,
            l.duedate,
            l.returndate,
            l.status,
            f.fineid,
            f.amount AS FineAmount,
            f.ispaid AS FinePaid,
            CASE 
                WHEN l.status = 'Borrowed' AND l.duedate < CURRENT_TIMESTAMP 
                THEN 'Overdue'
                WHEN l.status = 'Returned' AND l.returndate > l.duedate
                THEN 'Returned Late'
                ELSE l.status
            END AS DisplayStatus
        FROM loans l
        JOIN books b ON l.bookid = b.bookid
        JOIN users u ON l.userid = u.userid
        LEFT JOIN users issuer ON l.issuedby = issuer.userid
        LEFT JOIN users returner ON l.returnedby = returner.userid
        LEFT JOIN fines f ON l.loanid = f.loanid
        WHERE (p_StartDate IS NULL OR l.issuedate >= p_StartDate)
          AND (p_EndDate IS NULL OR l.issuedate <= p_EndDate)
          AND (p_UniversityId IS NULL OR u.universityid LIKE '%' || p_UniversityId || '%')
          AND (p_Status IS NULL OR l.status = p_Status)
        ORDER BY l.issuedate DESC;
END usp_GetLoanReport;
/

-- ================================================================
-- 11. PROCEDURE: Update Book Details
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_UpdateBook(
    p_BookId            IN  NUMBER,
    p_Title             IN  VARCHAR2,
    p_ISBN              IN  VARCHAR2,
    p_AuthorId          IN  NUMBER,
    p_CategoryId        IN  NUMBER,
    p_Description       IN  VARCHAR2 DEFAULT NULL,
    p_Keywords          IN  VARCHAR2 DEFAULT NULL,
    p_TotalCopies       IN  NUMBER,
    p_ShelfLocation     IN  VARCHAR2,
    p_Status            IN  VARCHAR2,
    p_CoverImage        IN  VARCHAR2 DEFAULT NULL,
    p_Result            OUT VARCHAR2,
    p_Message           OUT VARCHAR2
)
IS
    v_OldTotalCopies    NUMBER;
    v_BorrowedCount     NUMBER;
    v_ReadyReservations NUMBER;
    v_NewAvailable      NUMBER;
BEGIN
    p_Result := 'FAILED';
    p_Message := '';

    SELECT totalcopies INTO v_OldTotalCopies
    FROM books
    WHERE bookid = p_BookId;

    IF v_OldTotalCopies IS NULL THEN
        p_Message := 'Book not found.';
        RETURN;
    END IF;

    SELECT COUNT(*) INTO v_BorrowedCount
    FROM loans
    WHERE bookid = p_BookId AND status = 'Borrowed';

    SELECT COUNT(*) INTO v_ReadyReservations
    FROM reservations
    WHERE bookid = p_BookId AND status = 'Ready';

    v_NewAvailable := p_TotalCopies - v_BorrowedCount - v_ReadyReservations;
    IF v_NewAvailable < 0 THEN
        v_NewAvailable := 0;
    END IF;

    BEGIN
        UPDATE books
        SET title = p_Title,
            isbn = p_ISBN,
            authorid = p_AuthorId,
            categoryid = p_CategoryId,
            description = NVL(p_Description, description),
            keywords = NVL(p_Keywords, keywords),
            totalcopies = p_TotalCopies,
            availablecopies = v_NewAvailable,
            shelflocation = p_ShelfLocation,
            status = p_Status,
            coverimage = NVL(p_CoverImage, coverimage),
            updatedat = CURRENT_TIMESTAMP
        WHERE bookid = p_BookId;

        p_Result := 'SUCCESS';
        p_Message := 'Book updated successfully. Available copies recalculated to ' || v_NewAvailable || '.';
        
        COMMIT;
    EXCEPTION
        WHEN OTHERS THEN
            ROLLBACK;
            p_Result := 'FAILED';
            p_Message := 'Error: ' || SQLERRM;
    END;
END usp_UpdateBook;
/

-- ================================================================
-- 12. PROCEDURE: Get Book Details
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_GetBookDetails(
    p_BookId    IN  NUMBER,
    p_Cursor    OUT SYS_REFCURSOR
)
IS
BEGIN
    OPEN p_Cursor FOR
        SELECT 
            b.bookid,
            b.title,
            b.isbn,
            b.authorid,
            a.authorname,
            b.categoryid,
            c.categoryname,
            b.description,
            b.keywords,
            b.coverimage,
            b.totalcopies,
            b.availablecopies,
            b.shelflocation,
            b.status,
            b.createdat,
            b.updatedat,
            (SELECT COUNT(*) FROM loans WHERE bookid = b.bookid AND status = 'Borrowed') AS BorrowedCopies,
            (SELECT COUNT(*) FROM reservations WHERE bookid = b.bookid AND status = 'Ready') AS ReservedCopies
        FROM books b
        LEFT JOIN authors a ON b.authorid = a.authorid
        LEFT JOIN categories c ON b.categoryid = c.categoryid
        WHERE b.bookid = p_BookId;
END usp_GetBookDetails;
/

-- ================================================================
-- 13. PROCEDURE: Search Books
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_SearchBooks(
    p_SearchTerm    IN  VARCHAR2 DEFAULT NULL,
    p_CategoryId    IN  NUMBER DEFAULT NULL,
    p_AuthorId      IN  NUMBER DEFAULT NULL,
    p_AvailableOnly IN  NUMBER DEFAULT 0,
    p_Cursor        OUT SYS_REFCURSOR
)
IS
BEGIN
    OPEN p_Cursor FOR
        SELECT 
            b.bookid,
            b.title,
            b.isbn,
            a.authorname,
            c.categoryname,
            b.totalcopies,
            b.availablecopies,
            b.shelflocation,
            b.status,
            b.coverimage
        FROM books b
        LEFT JOIN authors a ON b.authorid = a.authorid
        LEFT JOIN categories c ON b.categoryid = c.categoryid
        WHERE (p_SearchTerm IS NULL 
            OR UPPER(b.title) LIKE '%' || UPPER(p_SearchTerm) || '%'
            OR UPPER(b.isbn) LIKE '%' || UPPER(p_SearchTerm) || '%'
            OR UPPER(a.authorname) LIKE '%' || UPPER(p_SearchTerm) || '%'
            OR UPPER(c.categoryname) LIKE '%' || UPPER(p_SearchTerm) || '%')
          AND (p_CategoryId IS NULL OR b.categoryid = p_CategoryId)
          AND (p_AuthorId IS NULL OR b.authorid = p_AuthorId)
          AND (p_AvailableOnly = 0 OR b.availablecopies > 0)
        ORDER BY b.title;
END usp_SearchBooks;
/

-- ================================================================
-- 14. PROCEDURE: Get Fine Report
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_GetFineReport(
    p_Cursor OUT SYS_REFCURSOR,
    p_IsPaid IN NUMBER DEFAULT NULL
)
IS
BEGIN
    OPEN p_Cursor FOR
        SELECT 
            f.fineid,
            f.loanid,
            b.title AS BookTitle,
            u.name AS MemberName,
            u.universityid,
            f.amount,
            f.finedate,
            f.paiddate,
            f.ispaid,
            f.remarks,
            l.duedate,
            l.returndate,
            CASE 
                WHEN f.ispaid = 1 THEN 'Paid'
                ELSE 'Unpaid'
            END AS PaymentStatus
        FROM fines f
        JOIN loans l ON f.loanid = l.loanid
        JOIN books b ON l.bookid = b.bookid
        JOIN users u ON l.userid = u.userid
        WHERE (p_IsPaid IS NULL OR f.ispaid = p_IsPaid)
        ORDER BY f.finedate DESC;
END usp_GetFineReport;
/

-- ================================================================
-- 15. PROCEDURE: Get Reservation Report
-- ================================================================

CREATE OR REPLACE PROCEDURE usp_GetReservationReport(
    p_Cursor OUT SYS_REFCURSOR,
    p_UniversityId IN VARCHAR2 DEFAULT NULL,
    p_Status IN VARCHAR2 DEFAULT NULL
)
IS
BEGIN
    OPEN p_Cursor FOR
        SELECT 
            r.reservationid,
            b.title AS BookTitle,
            b.isbn,
            u.name AS MemberName,
            u.universityid,
            r.reservationdate,
            r.expirydate,
            r.status,
            CASE 
                WHEN r.status = 'Ready' AND r.expirydate < CURRENT_TIMESTAMP
                THEN 'Expired'
                ELSE r.status
            END AS DisplayStatus,
            CASE 
                WHEN r.status = 'Ready' THEN 
                    CASE 
                        WHEN r.expirydate < CURRENT_TIMESTAMP THEN 'Expired'
                        ELSE 'Available to Claim'
                    END
                ELSE ''
            END AS ActionStatus
        FROM reservations r
        JOIN books b ON r.bookid = b.bookid
        JOIN users u ON r.userid = u.userid
        WHERE (p_UniversityId IS NULL OR u.universityid LIKE '%' || p_UniversityId || '%')
          AND (p_Status IS NULL OR r.status = p_Status)
        ORDER BY r.reservationdate DESC;
END usp_GetReservationReport;
/

-- ================================================================
-- VERIFICATION QUERIES
-- ================================================================

SELECT 
    OBJECT_NAME,
    OBJECT_TYPE,
    STATUS,
    CREATED,
    LAST_DDL_TIME
FROM USER_OBJECTS
WHERE OBJECT_TYPE = 'PROCEDURE'
AND OBJECT_NAME LIKE 'USP_%'
ORDER BY OBJECT_NAME;

SELECT COUNT(*) AS TotalProcedures
FROM USER_OBJECTS
WHERE OBJECT_TYPE = 'PROCEDURE'
AND OBJECT_NAME LIKE 'USP_%';

PROMPT ================================================================
PROMPT All stored procedures created successfully!
PROMPT Total procedures: 15
PROMPT ================================================================