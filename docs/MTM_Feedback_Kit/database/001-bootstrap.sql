-- DBA only. Run only for an empty, newly provisioned feedback schema.
-- Use a stop-on-error client. For sandbox setup see database/README.md.
CREATE DATABASE mtm_feedback CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE mtm_feedback;

CREATE TABLE winui3_app (
 app VARCHAR(24) CHARACTER SET ascii COLLATE ascii_bin PRIMARY KEY,
 label VARCHAR(64) NOT NULL
) ENGINE=InnoDB;
INSERT INTO winui3_app VALUES ('WAITLIST','MTM Waitlist'),('RECEIVING','MTM Receiving'),('WIP','MTM WIP');

CREATE TABLE winui3_ticket (
 id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
 app VARCHAR(24) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
 request_id CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
 actor VARCHAR(96) COLLATE utf8mb4_bin NOT NULL,
 kind VARCHAR(12) NOT NULL,
 title VARCHAR(140) NOT NULL,
 detail TEXT NOT NULL,
 impact VARCHAR(16) NULL,
 category VARCHAR(60) NOT NULL,
 page_key VARCHAR(100) NOT NULL,
 build_tag VARCHAR(48) NOT NULL,
 state VARCHAR(24) NOT NULL DEFAULT 'Submitted',
 revision INT UNSIGNED NOT NULL DEFAULT 1,
 created_utc DATETIME(6) NOT NULL,
 updated_utc DATETIME(6) NOT NULL,
 UNIQUE KEY uq_request(app,request_id),
 KEY mine(app,actor,updated_utc),
 KEY inbox(state,app,updated_utc),
 CONSTRAINT fk_ticket_app FOREIGN KEY(app) REFERENCES winui3_app(app)
) ENGINE=InnoDB;
CREATE TABLE winui3_history (
 ticket BIGINT UNSIGNED NOT NULL,
 revision INT UNSIGNED NOT NULL,
 state VARCHAR(24) NOT NULL,
 changed_by VARCHAR(96) COLLATE utf8mb4_bin NOT NULL,
 reply VARCHAR(1000) NULL,
 changed_utc DATETIME(6) NOT NULL,
 PRIMARY KEY(ticket,revision),
 FOREIGN KEY(ticket) REFERENCES winui3_ticket(id)
) ENGINE=InnoDB;
CREATE TABLE winui3_diagnostic (
 ticket BIGINT UNSIGNED PRIMARY KEY,
 safe_context JSON NOT NULL,
 expires_utc DATETIME NOT NULL,
 KEY expiry(expires_utc),
 FOREIGN KEY(ticket) REFERENCES winui3_ticket(id)
) ENGINE=InnoDB;
CREATE TABLE winui3_publication (
 ticket BIGINT UNSIGNED PRIMARY KEY,
 public_title VARCHAR(140) NOT NULL,
 public_summary VARCHAR(1000) NOT NULL,
 approved_utc DATETIME NULL,
 FOREIGN KEY(ticket) REFERENCES winui3_ticket(id)
) ENGINE=InnoDB;
CREATE TABLE winui3_vote (
 ticket BIGINT UNSIGNED NOT NULL,
 actor VARCHAR(96) COLLATE utf8mb4_bin NOT NULL,
 created_utc DATETIME NOT NULL,
 PRIMARY KEY(ticket,actor),
 FOREIGN KEY(ticket) REFERENCES winui3_ticket(id)
) ENGINE=InnoDB;

CREATE SQL SECURITY DEFINER VIEW winui3_board AS
 SELECT t.app,t.id,t.kind,t.state,p.public_title,p.public_summary,
 (SELECT COUNT(*) FROM winui3_vote v WHERE v.ticket=t.id) AS supporters
 FROM winui3_publication p JOIN winui3_ticket t ON t.id=p.ticket
 WHERE p.approved_utc IS NOT NULL;
CREATE SQL SECURITY DEFINER VIEW winui3_totals AS
 SELECT app,kind,state,COUNT(*) AS total,MIN(created_utc) AS oldest_utc
 FROM winui3_ticket GROUP BY app,kind,state;

DELIMITER $$
CREATE FUNCTION winui3_reference(p_Id BIGINT UNSIGNED)
RETURNS VARCHAR(24) DETERMINISTIC NO SQL SQL SECURITY INVOKER
RETURN CONCAT('FB-',p_Id)$$

CREATE PROCEDURE winui3_ticket_Submit(
 IN p_App VARCHAR(24), IN p_RequestId CHAR(36), IN p_Actor VARCHAR(96),
 IN p_Kind VARCHAR(12), IN p_Title VARCHAR(140), IN p_Detail TEXT,
 IN p_Impact VARCHAR(16), IN p_Category VARCHAR(60), IN p_PageKey VARCHAR(100),
 IN p_BuildTag VARCHAR(48), OUT p_Id BIGINT UNSIGNED,
 OUT p_Status INT, OUT p_ErrorMsg VARCHAR(255))
SQL SECURITY DEFINER
submit_body: BEGIN
 DECLARE v_Now DATETIME(6);
 DECLARE EXIT HANDLER FOR SQLEXCEPTION
 BEGIN
  ROLLBACK;
  SET p_Status=-1,p_Id=NULL,p_ErrorMsg='Feedback could not be saved.';
 END;
 SET p_Id=NULL,p_Status=-2,p_ErrorMsg='Check the feedback fields.';
 IF COALESCE(p_Kind,'') NOT IN ('Bug','Suggestion')
 OR COALESCE(TRIM(p_Actor),'')='' OR COALESCE(TRIM(p_Title),'')=''
 OR COALESCE(TRIM(p_Detail),'')='' OR CHAR_LENGTH(p_Detail)>4000
 OR COALESCE(TRIM(p_Category),'')='' OR COALESCE(TRIM(p_PageKey),'')=''
 OR COALESCE(TRIM(p_BuildTag),'')=''
 OR COALESCE(p_RequestId,'') NOT REGEXP '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$'
 OR NOT EXISTS (SELECT 1 FROM winui3_app WHERE app=p_App)
 OR (p_Kind='Bug' AND COALESCE(p_Impact,'') NOT IN ('Blocked','Workaround','Slow','Visual'))
 OR (p_Kind='Suggestion' AND p_Impact IS NOT NULL) THEN LEAVE submit_body; END IF;
 SET v_Now=UTC_TIMESTAMP(6);
 START TRANSACTION;
 INSERT INTO winui3_ticket(app,request_id,actor,kind,title,detail,impact,category,page_key,build_tag,created_utc,updated_utc)
 VALUES(p_App,p_RequestId,p_Actor,p_Kind,p_Title,p_Detail,p_Impact,p_Category,p_PageKey,p_BuildTag,v_Now,v_Now)
 ON DUPLICATE KEY UPDATE id=LAST_INSERT_ID(id);
 SET p_Id=LAST_INSERT_ID();
 IF NOT EXISTS (SELECT 1 FROM winui3_ticket WHERE id=p_Id AND app=p_App
 AND BINARY actor=BINARY p_Actor AND BINARY title=BINARY p_Title AND BINARY detail=BINARY p_Detail
 AND BINARY kind=BINARY p_Kind AND (BINARY impact <=> BINARY p_Impact)
 AND BINARY category=BINARY p_Category AND BINARY page_key=BINARY p_PageKey AND BINARY build_tag=BINARY p_BuildTag)
 THEN
  ROLLBACK;
  SET p_Id=NULL,p_Status=-3,p_ErrorMsg='Request ID already used with different contents.';
  LEAVE submit_body;
 END IF;
 INSERT INTO winui3_history(ticket,revision,state,changed_by,changed_utc)
 VALUES(p_Id,1,'Submitted',p_Actor,v_Now) ON DUPLICATE KEY UPDATE revision=1;
 COMMIT;
 SET p_Status=1,p_ErrorMsg='';
END$$

CREATE PROCEDURE winui3_ticket_ListMine(IN p_App VARCHAR(24), IN p_Actor VARCHAR(96),
 OUT p_Status INT, OUT p_ErrorMsg VARCHAR(255))
SQL SECURITY DEFINER
BEGIN
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_Status=-1,p_ErrorMsg='Unable to read feedback.'; END;
 SELECT winui3_reference(t.id) AS reference,t.title,t.kind,t.state,t.revision,t.updated_utc,h.reply
 FROM winui3_ticket t JOIN winui3_history h ON h.ticket=t.id AND h.revision=t.revision
 WHERE t.app=p_App AND t.actor=p_Actor ORDER BY t.updated_utc DESC,t.id DESC LIMIT 100;
 SET p_Status=IF(FOUND_ROWS()>0,1,0),p_ErrorMsg='';
END$$

CREATE PROCEDURE winui3_ticket_Review(IN p_App VARCHAR(24), IN p_Id BIGINT UNSIGNED,
 IN p_Revision INT UNSIGNED, IN p_Reviewer VARCHAR(96), IN p_State VARCHAR(24),
 IN p_Reply VARCHAR(1000), OUT p_Status INT, OUT p_ErrorMsg VARCHAR(255))
SQL SECURITY DEFINER
review_body: BEGIN
 DECLARE v_Now DATETIME(6);
 DECLARE EXIT HANDLER FOR SQLEXCEPTION
 BEGIN ROLLBACK; SET p_Status=-1,p_ErrorMsg='Review failed.'; END;
 SET p_Status=-2,p_ErrorMsg='Check reviewer and status.';
 IF COALESCE(TRIM(p_Reviewer),'')='' OR COALESCE(p_State,'') NOT IN
 ('Under Review','Awaiting Information','Confirmed','Under Investigation','Accepted','Planned',
 'In Progress','Pending Testing','Fixed','Implemented','Released','Closed','Duplicate','Unable to Reproduce','Declined')
 OR COALESCE(TRIM(p_Reply),'')='' THEN LEAVE review_body; END IF;
 SET v_Now=UTC_TIMESTAMP(6);
 START TRANSACTION;
 UPDATE winui3_ticket SET state=p_State,revision=revision+1,updated_utc=v_Now
 WHERE id=p_Id AND app=p_App AND revision=p_Revision
 AND ((kind='Bug' AND p_State NOT IN ('Accepted','Planned','Implemented','Declined'))
 OR (kind='Suggestion' AND p_State NOT IN ('Confirmed','Under Investigation','Fixed','Unable to Reproduce')));
 IF ROW_COUNT()<>1 THEN
  ROLLBACK;
  SET p_Status=-4,p_ErrorMsg='Refresh the report and verify its status.';
  LEAVE review_body;
 END IF;
 INSERT INTO winui3_history VALUES(p_Id,p_Revision+1,p_State,p_Reviewer,p_Reply,v_Now);
 COMMIT;
 SET p_Status=1,p_ErrorMsg='';
END$$
DELIMITER ;
