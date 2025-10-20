create table `User` (
	Id bigint unsigned primary key auto_increment,
	Code CHAR(50) not null,
    Firstname text,
    Lastname text,
    Email text not null,
    PasswordSalt longtext not null,
    PasswordHash longtext not null,
    BirthDay datetime,
    Phone text,
    Gender int default(0),
    DefaultOrganizationId bigint unsigned,
    Avatar text,
    Status int default(10) not null,
    Height int,
    Weight int,
    HealthDocuments json,
    CreateDate datetime default(NOW()),
    CreateUser bigint unsigned,
    UpdateDate datetime,
    UpdateUser bigint unsigned,
    DeleteDate datetime,
    DeleteUser bigint unsigned
);

alter table `User` ADD CONSTRAINT UNIQUE (Code);
alter table `User` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table `User` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table `User` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


create table `Organization` (
	Id bigint unsigned primary key auto_increment,
    Code CHAR(50) not null,
    Name text not null,
    Description longtext,
    Email text,
    Phone text,
    Address text,
    Logo text,
    Status int default(10) not null,
    CreateDate datetime default(NOW()),
    CreateUser bigint unsigned,
    UpdateDate datetime,
    UpdateUser bigint unsigned,
    DeleteDate datetime,
    DeleteUser bigint unsigned
);

alter table `Organization` ADD CONSTRAINT UNIQUE (Code);
alter table `Organization` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table `Organization` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table `Organization` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


alter table `User` ADD CONSTRAINT FOREIGN KEY (DefaultOrganizationId) REFERENCES `Organization`(Id);


create table OrganizationUser (
	Id bigint unsigned primary key auto_increment,
    OrganizationId bigint unsigned,
    UserId bigint unsigned not null,
    Role int not null,
    Status int default(10) not null,
    CreateDate datetime default(NOW()),
    CreateUser bigint unsigned,
    UpdateDate datetime,
    UpdateUser bigint unsigned,
    DeleteDate datetime,
    DeleteUser bigint unsigned
);

alter table OrganizationUser ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);
alter table OrganizationUser ADD CONSTRAINT FOREIGN KEY (OrganizationId) REFERENCES `Organization`(Id);
alter table OrganizationUser ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table OrganizationUser ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table OrganizationUser ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);



create table RefreshToken (
	Id bigint unsigned primary key auto_increment,
    Value text not null,
    Token longtext not null,
    Expiration datetime not null,
    IPAddress text,
    IsUsed bit(1) default(0) not null,
    UserId bigint unsigned not null,
    Status int default(10) not null,
    CreateDate datetime default(NOW()),
    CreateUser bigint unsigned,
    UpdateDate datetime,
    UpdateUser bigint unsigned,
    DeleteDate datetime,
    DeleteUser bigint unsigned
);

alter table RefreshToken ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table RefreshToken ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table RefreshToken ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);
alter table RefreshToken ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);


create table Folder (
	Id bigint unsigned primary key auto_increment,
    Code CHAR(50) not null,
    Name text not null,
    Description longtext,
    Status int default(10) not null,
    CreateDate datetime default(NOW()),
    CreateUser bigint unsigned,
    UpdateDate datetime,
    UpdateUser bigint unsigned,
    DeleteDate datetime,
    DeleteUser bigint unsigned
);

alter table Folder ADD CONSTRAINT UNIQUE (Code);
alter table Folder ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table Folder ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table Folder ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


create table `Medium` (
	Id bigint unsigned primary key auto_increment,
    Code CHAR(50) not null,
    Name text not null,
    Image text not null,
    Size int,
    FolderId bigint unsigned,
    Status int default(10) not null,
    CreateDate datetime default(NOW()),
    CreateUser bigint unsigned,
    UpdateDate datetime,
    UpdateUser bigint unsigned,
    DeleteDate datetime,
    DeleteUser bigint unsigned
);

alter table `Medium` ADD CONSTRAINT UNIQUE (Code);
alter table `Medium` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table `Medium` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table `Medium` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);
alter table `Medium` ADD CONSTRAINT FOREIGN KEY (FolderId) REFERENCES Folder(Id);


create table `Language` (
	Id bigint unsigned primary key auto_increment,
    Code CHAR(50) not null,
    Name text not null,
    Image text,
    OrderView int,
    Status int default(10) not null,
    CreateDate datetime default(NOW()),
    CreateUser bigint unsigned,
    UpdateDate datetime,
    UpdateUser bigint unsigned,
    DeleteDate datetime,
    DeleteUser bigint unsigned
);

alter table `Language` ADD CONSTRAINT UNIQUE (Code);
alter table `Language` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table `Language` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table `Language` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);



alter table Folder add OrganizationId bigint unsigned not null;
alter table Folder ADD CONSTRAINT FOREIGN KEY (OrganizationId) REFERENCES `Organization`(Id);

alter table `Medium` add OrganizationId bigint unsigned not null;
alter table `Medium` ADD CONSTRAINT FOREIGN KEY (OrganizationId) REFERENCES `Organization`(Id);
alter table `Medium` modify Size bigint unsigned;
alter table `Medium` add Prefix text;

alter table Folder add IsDefault int default(0);
alter table `User` add Type int not null;



create table UserHashCode (
	Id bigint unsigned primary key auto_increment,
    UserId bigint unsigned not null,
    Email text not null,
    HashCode char(50) not null,
    ExpirationDate datetime not null,
    IsUsed bit(1) not null default(0),
    Type int not null,
    Status int default(10) not null,
    CreateDate datetime default(NOW()),
    CreateUser bigint unsigned,
    UpdateDate datetime,
    UpdateUser bigint unsigned,
    DeleteDate datetime,
    DeleteUser bigint unsigned
);

alter table UserHashCode ADD CONSTRAINT UNIQUE (HashCode);
alter table UserHashCode ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table UserHashCode ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table UserHashCode ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);
alter table UserHashCode ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);


create table UserOTP (
	Id bigint unsigned primary key auto_increment,
    UserId bigint unsigned not null,
    Email text not null,
    OTP char(50) not null,
    ExpirationDate datetime not null,
    IsUsed bit(1) not null default(0),
    Type int not null,
    Status int default(10) not null,
    CreateDate datetime default(NOW()),
    CreateUser bigint unsigned,
    UpdateDate datetime,
    UpdateUser bigint unsigned,
    DeleteDate datetime,
    DeleteUser bigint unsigned
);

alter table UserOTP ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table UserOTP ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table UserOTP ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);
alter table UserOTP ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);


alter table UserOTP add Firstname text;
alter table UserOTP add Lastname text;

alter table UserHashCode add Firstname text;
alter table UserHashCode add Lastname text;


alter table RefreshToken modify IsUsed int default(0);
alter table UserHashCode modify IsUsed int default(0);
alter table UserOTP modify IsUsed int default(0);


alter table Folder modify OrganizationId bigint unsigned null;
alter table Medium modify OrganizationId bigint unsigned null;


alter table UserHashCode modify UserId bigint unsigned null;
alter table UserOTP modify UserId bigint unsigned null;


alter table UserOTP add OrganizationId bigint unsigned null;
alter table UserOTP ADD CONSTRAINT FOREIGN KEY (OrganizationId) REFERENCES Organization(Id);

alter table UserHashCode add OrganizationId bigint unsigned null;
alter table UserHashCode ADD CONSTRAINT FOREIGN KEY (OrganizationId) REFERENCES Organization(Id);

create table `Country` (
	Id bigint unsigned primary key auto_increment,
	Code CHAR(50) not null,
    Name text,
    PhonePrefix text,
    PhonePrefixDescription longtext,
    Status int default(10) not null,
    CreateDate datetime default(NOW()),
    CreateUser bigint unsigned,
    UpdateDate datetime,
    UpdateUser bigint unsigned,
    DeleteDate datetime,
    DeleteUser bigint unsigned
);

alter table Country ADD CONSTRAINT UNIQUE (Code);
alter table Country ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table Country ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table Country ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);

alter table Organization ADD CountryId bigint unsigned null;
alter table Organization ADD PhoneCountryId bigint unsigned null;
alter table Organization ADD CONSTRAINT FOREIGN KEY (CountryId) REFERENCES `Country`(Id);
alter table Organization ADD CONSTRAINT FOREIGN KEY (PhoneCountryId) REFERENCES `Country`(Id);


INSERT INTO `Language` (`Id`, `Code`, `Name`, `Image`, `OrderView`, `Status`, `CreateDate`) VALUES ('1', 'en', 'English', '', '0', '10', '2025-01-01 13:40:26');
INSERT INTO `Language` (`Id`, `Code`, `Name`, `Image`, `OrderView`, `Status`, `CreateDate`) VALUES ('2', 'cn', 'Chinese', '', '0', '10', '2025-01-01 13:40:34');
INSERT INTO `Language` (`Id`, `Code`, `Name`, `OrderView`, `Status`, `CreateDate`) VALUES ('3', 'vn', 'Tiếng Việt', '0', '10', '2025-01-01 13:40:34');


INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('1', 'US', 'USA', '+1', '+1 (USA)', '10', '2025-02-04 17:47:03');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('2', 'GB', 'UK', '+44', '+44 (UK)', '10', '2025-02-04 17:47:04');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('3', 'AU', 'Australia', '+61', '+61 (Australia)', '10', '2025-02-04 17:47:04');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('4', 'DE', 'Germany', '+49', '+49 (Germany)', '10', '2025-02-04 17:47:04');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('5', 'FR', 'France', '+33', '+33 (France)', '10', '2025-02-04 17:47:04');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('6', 'JP', 'Japan', '+81', '+81 (Japan)', '10', '2025-02-04 17:47:05');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('7', 'CN', 'China', '+86', '+86 (China)', '10', '2025-02-04 17:47:05');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('8', 'IN', 'India', '+91', '+91 (India)', '10', '2025-02-04 17:47:05');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('9', 'RU', 'Russia', '+7', '+7 (Russia)', '10', '2025-02-04 17:47:05');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('10', 'KR', 'South Korea', '+82', '+82 (South Korea)', '10', '2025-02-04 17:47:05');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('11', 'MX', 'Mexico', '+52', '+52 (Mexico)', '10', '2025-02-04 17:47:06');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('12', 'BR', 'Brazil', '+55', '+55 (Brazil)', '10', '2025-02-04 17:47:06');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('13', 'IT', 'Italy', '+39', '+39 (Italy)', '10', '2025-02-04 17:47:06');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('14', 'ES', 'Spain', '+34', '+34 (Spain)', '10', '2025-02-04 17:47:06');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('15', 'TR', 'Turkey', '+90', '+90 (Turkey)', '10', '2025-02-04 17:47:06');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('16', 'VN', 'Vietnam', '+84', '+84 (Vietnam)', '10', '2025-02-04 17:47:07');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('17', 'SG', 'Singapore', '+65', '+65 (Singapore)', '10', '2025-02-04 17:47:07');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('18', 'MY', 'Malaysia', '+60', '+60 (Malaysia)', '10', '2025-02-04 17:47:07');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('19', 'PH', 'Philippines', '+63', '+63 (Philippines)', '10', '2025-02-04 17:47:07');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('20', 'TH', 'Thailand', '+66', '+66 (Thailand)', '10', '2025-02-04 17:47:07');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('21', 'ID', 'Indonesia', '+62', '+62 (Indonesia)', '10', '2025-02-04 17:47:08');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('22', 'NZ', 'New Zealand', '+64', '+64 (New Zealand)', '10', '2025-02-04 17:47:08');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('23', 'ZA', 'South Africa', '+27', '+27 (South Africa)', '10', '2025-02-04 17:47:08');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('24', 'EG', 'Egypt', '+20', '+20 (Egypt)', '10', '2025-02-04 17:47:08');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('25', 'AE', 'UAE', '+971', '+971 (UAE)', '10', '2025-02-04 17:47:08');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('26', 'SA', 'Saudi Arabia', '+966', '+966 (Saudi Arabia)', '10', '2025-02-04 17:47:09');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('27', 'PK', 'Pakistan', '+92', '+92 (Pakistan)', '10', '2025-02-04 17:47:09');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('28', 'IR', 'Iran', '+98', '+98 (Iran)', '10', '2025-02-04 17:47:09');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('29', 'AF', 'Afghanistan', '+93', '+93 (Afghanistan)', '10', '2025-02-04 17:47:09');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('30', 'BD', 'Bangladesh', '+880', '+880 (Bangladesh)', '10', '2025-02-04 17:47:09');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('31', 'NP', 'Nepal', '+977', '+977 (Nepal)', '10', '2025-02-04 17:47:10');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('32', 'LK', 'Sri Lanka', '+94', '+94 (Sri Lanka)', '10', '2025-02-04 17:47:10');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('33', 'MM', 'Myanmar', '+95', '+95 (Myanmar)', '10', '2025-02-04 17:47:10');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('34', 'KH', 'Cambodia', '+855', '+855 (Cambodia)', '10', '2025-02-04 17:47:11');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('35', 'LA', 'Laos', '+856', '+856 (Laos)', '10', '2025-02-04 17:47:11');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('36', 'BN', 'Brunei', '+673', '+673 (Brunei)', '10', '2025-02-04 17:47:11');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('37', 'TL', 'Timor-Leste', '+670', '+670 (Timor-Leste)', '10', '2025-02-04 17:47:11');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('38', 'AQ', 'Antarctica', '+672', '+672 (Antarctica)', '10', '2025-02-04 17:47:12');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('39', 'FI', 'Finland', '+358', '+358 (Finland)', '10', '2025-02-04 17:47:12');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('40', 'SE', 'Sweden', '+46', '+46 (Sweden)', '10', '2025-02-04 17:47:12');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('41', 'NO', 'Norway', '+47', '+47 (Norway)', '10', '2025-02-04 17:47:12');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('42', 'DK', 'Denmark', '+45', '+45 (Denmark)', '10', '2025-02-04 17:47:12');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('43', 'NL', 'Netherlands', '+31', '+31 (Netherlands)', '10', '2025-02-04 17:47:13');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('44', 'BE', 'Belgium', '+32', '+32 (Belgium)', '10', '2025-02-04 17:47:13');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('45', 'CH', 'Switzerland', '+41', '+41 (Switzerland)', '10', '2025-02-04 17:47:13');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('46', 'AT', 'Austria', '+43', '+43 (Austria)', '10', '2025-02-04 17:47:13');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('47', 'PL', 'Poland', '+48', '+48 (Poland)', '10', '2025-02-04 17:47:13');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('48', 'CZ', 'Czech Republic', '+420', '+420 (Czech Republic)', '10', '2025-02-04 17:47:14');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('49', 'HU', 'Hungary', '+36', '+36 (Hungary)', '10', '2025-02-04 17:47:14');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('50', 'GR', 'Greece', '+30', '+30 (Greece)', '10', '2025-02-04 17:47:14');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('51', 'PT', 'Portugal', '+351', '+351 (Portugal)', '10', '2025-02-04 17:47:14');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('52', 'IE', 'Ireland', '+353', '+353 (Ireland)', '10', '2025-02-04 17:47:14');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('53', 'IS', 'Iceland', '+354', '+354 (Iceland)', '10', '2025-02-04 17:47:15');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('54', 'EE', 'Estonia', '+372', '+372 (Estonia)', '10', '2025-02-04 17:47:15');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('55', 'LV', 'Latvia', '+371', '+371 (Latvia)', '10', '2025-02-04 17:47:15');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('56', 'LT', 'Lithuania', '+370', '+370 (Lithuania)', '10', '2025-02-04 17:47:15');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('57', 'HR', 'Croatia', '+385', '+385 (Croatia)', '10', '2025-02-04 17:47:15');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('58', 'SI', 'Slovenia', '+386', '+386 (Slovenia)', '10', '2025-02-04 17:47:16');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('59', 'BA', 'Bosnia and Herzegovina', '+387', '+387 (Bosnia and Herzegovina)', '10', '2025-02-04 17:47:16');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('60', 'MK', 'North Macedonia', '+389', '+389 (North Macedonia)', '10', '2025-02-04 17:47:16');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('61', 'RS', 'Serbia', '+381', '+381 (Serbia)', '10', '2025-02-04 17:47:16');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('62', 'ME', 'Montenegro', '+382', '+382 (Montenegro)', '10', '2025-02-04 17:47:16');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('63', 'XK', 'Kosovo', '+383', '+383 (Kosovo)', '10', '2025-02-04 17:47:17');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('64', 'AL', 'Albania', '+355', '+355 (Albania)', '10', '2025-02-04 17:47:17');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('65', 'AD', 'Andorra', '+376', '+376 (Andorra)', '10', '2025-02-04 17:47:17');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('66', 'MC', 'Monaco', '+377', '+377 (Monaco)', '10', '2025-02-04 17:47:17');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('67', 'SM', 'San Marino', '+378', '+378 (San Marino)', '10', '2025-02-04 17:47:17');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('68', 'VA', 'Vatican City', '+379', '+379 (Vatican City)', '10', '2025-02-04 17:47:18');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('69', 'UA', 'Ukraine', '+380', '+380 (Ukraine)', '10', '2025-02-04 17:47:18');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('70', 'BY', 'Belarus', '+375', '+375 (Belarus)', '10', '2025-02-04 17:47:18');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('71', 'AM', 'Armenia', '+374', '+374 (Armenia)', '10', '2025-02-04 17:47:18');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('72', 'AZ', 'Azerbaijan', '+994', '+994 (Azerbaijan)', '10', '2025-02-04 17:47:18');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('73', 'GE', 'Georgia', '+995', '+995 (Georgia)', '10', '2025-02-04 17:47:19');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('74', 'KG', 'Kyrgyzstan', '+996', '+996 (Kyrgyzstan)', '10', '2025-02-04 17:47:19');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('75', 'UZ', 'Uzbekistan', '+998', '+998 (Uzbekistan)', '10', '2025-02-04 17:47:19');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('76', 'TJ', 'Tajikistan', '+992', '+992 (Tajikistan)', '10', '2025-02-04 17:47:19');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('77', 'TM', 'Turkmenistan', '+993', '+993 (Turkmenistan)', '10', '2025-02-04 17:47:19');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('78', 'KP', 'North Korea', '+850', '+850 (North Korea)', '10', '2025-02-04 17:47:20');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('79', 'HK', 'Hong Kong', '+852', '+852 (Hong Kong)', '10', '2025-02-04 17:47:20');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('80', 'MO', 'Macau', '+853', '+853 (Macau)', '10', '2025-02-04 17:47:20');
INSERT INTO `Country` (`Id`, `Code`, `Name`, `PhonePrefix`, `PhonePrefixDescription`, `Status`, `CreateDate`) VALUES ('81', 'TW', 'Taiwan', '+886', '+886 (Taiwan)', '10', '2025-02-04 17:47:20');

ALTER TABLE `User` ADD COLUMN `Allergies` JSON NULL COMMENT 'Danh sách các loại dị ứng của người dùng';
ALTER TABLE `User` ADD COLUMN `HealthConditions` JSON NULL COMMENT 'Danh sách tình trạng sức khỏe hiện tại';
ALTER TABLE `User` ADD COLUMN `CurrentMedications` JSON NULL COMMENT 'Danh sách thuốc đang sử dụng';


ALTER TABLE `ChatInfo` 
ADD COLUMN `Description` TEXT CHARACTER SET 'utf8mb4' COLLATE 'utf8mb4_unicode_ci' NULL DEFAULT NULL AFTER `CollectionName`;

-------- V2
CREATE TABLE `LifestyleCategory` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Name` VARCHAR(255) NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT now(),
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

alter table `LifestyleCategory` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table `LifestyleCategory` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table `LifestyleCategory` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `Lifestyle` (
  `Id` BIGINT UNSIGNED NOT NULL,
  `Name` VARCHAR(255) NOT NULL,
  `LifestyleCategoryId` BIGINT UNSIGNED NOT NULL,
  `Status` INT NOT NULL DEFAULT 10,
  `IsDefault` TINYINT NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `Lifestyle` ADD CONSTRAINT FOREIGN KEY (LifestyleCategoryId) REFERENCES `LifestyleCategory`(Id);
ALTER TABLE `Lifestyle` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `Lifestyle` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `Lifestyle` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `UserLifestyle` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `UserId` BIGINT UNSIGNED NOT NULL,
  `LifestyleId` BIGINT UNSIGNED NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `UserLifestyle` ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);
ALTER TABLE `UserLifestyle` ADD CONSTRAINT FOREIGN KEY (LifestyleId) REFERENCES `Lifestyle`(Id);
ALTER TABLE `UserLifestyle` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `UserLifestyle` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `UserLifestyle` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `MedicationCategory` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Name` VARCHAR(255) NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `MedicationCategory` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `MedicationCategory` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `MedicationCategory` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `Medication` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Name` VARCHAR(255) NOT NULL,
  `MedicationCategoryId` BIGINT UNSIGNED NOT NULL,
  `Status` INT NOT NULL DEFAULT 10,
  `IsDefault` TINYINT NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `Medication` ADD CONSTRAINT FOREIGN KEY (MedicationCategoryId) REFERENCES `MedicationCategory`(Id);
ALTER TABLE `Medication` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `Medication` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `Medication` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `MedicationFrequency` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Name` VARCHAR(255) NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `MedicationFrequency` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `MedicationFrequency` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `MedicationFrequency` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `MedicationTime` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Name` VARCHAR(255) NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `MedicationTime` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `MedicationTime` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `MedicationTime` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `UserMedication` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `UserId` BIGINT UNSIGNED NOT NULL,
  `MedicationId` BIGINT UNSIGNED NOT NULL,
  `Dosage` VARCHAR(255) NULL,
  `MedicationFrequencyId` BIGINT UNSIGNED NOT NULL,
  `MedicationTimeId` BIGINT UNSIGNED NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `UserMedication` ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);
ALTER TABLE `UserMedication` ADD CONSTRAINT FOREIGN KEY (MedicationId) REFERENCES `Medication`(Id);
ALTER TABLE `UserMedication` ADD CONSTRAINT FOREIGN KEY (MedicationFrequencyId) REFERENCES `MedicationFrequency`(Id);
ALTER TABLE `UserMedication` ADD CONSTRAINT FOREIGN KEY (MedicationTimeId) REFERENCES `MedicationTime`(Id);
ALTER TABLE `UserMedication` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `UserMedication` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `UserMedication` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);



CREATE TABLE `AllergyCategory` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Name` VARCHAR(255) NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `AllergyCategory` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `AllergyCategory` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `AllergyCategory` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `Severity` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Name` VARCHAR(255) NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `Severity` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `Severity` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `Severity` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `Allergy` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Name` VARCHAR(255) NOT NULL,
  `AllergyCategoryId` BIGINT UNSIGNED NOT NULL,
  `Status` INT NOT NULL DEFAULT 10,
  `IsDefault` TINYINT NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `Allergy` ADD CONSTRAINT FOREIGN KEY (AllergyCategoryId) REFERENCES `AllergyCategory`(Id);
ALTER TABLE `Allergy` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `Allergy` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `Allergy` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `AllergyUser` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `UserId` BIGINT UNSIGNED NOT NULL,
  `AllergyId` BIGINT UNSIGNED NOT NULL,
  `SeverityId` BIGINT UNSIGNED NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `AllergyUser` ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);
ALTER TABLE `AllergyUser` ADD CONSTRAINT FOREIGN KEY (AllergyId) REFERENCES `Allergy`(Id);
ALTER TABLE `AllergyUser` ADD CONSTRAINT FOREIGN KEY (SeverityId) REFERENCES `Severity`(Id);
ALTER TABLE `AllergyUser` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `AllergyUser` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `AllergyUser` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);

CREATE TABLE `HealthConditionCategory` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Name` VARCHAR(255) NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `HealthConditionCategory` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `HealthConditionCategory` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `HealthConditionCategory` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `HealthCondition` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Name` VARCHAR(255) NOT NULL,
  `HealthConditionCategoryId` BIGINT UNSIGNED NOT NULL,
  `Status` INT NOT NULL DEFAULT 10,
  `IsDefault` TINYINT NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `HealthCondition` ADD CONSTRAINT FOREIGN KEY (HealthConditionCategoryId) REFERENCES `HealthConditionCategory`(Id);
ALTER TABLE `HealthCondition` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `HealthCondition` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `HealthCondition` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);



CREATE TABLE `UserHealthCondition` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `UserId` BIGINT UNSIGNED NOT NULL,
  `HealthConditionId` BIGINT UNSIGNED NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `UserHealthCondition` ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);
ALTER TABLE `UserHealthCondition` ADD CONSTRAINT FOREIGN KEY (HealthConditionId) REFERENCES `HealthCondition`(Id);
ALTER TABLE `UserHealthCondition` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `UserHealthCondition` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `UserHealthCondition` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `BloodType` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Name` VARCHAR(255) NOT NULL,
  `Status` INT NOT NULL DEFAULT 10,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `BloodType` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `BloodType` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `BloodType` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);

ALTER TABLE `User` ADD COLUMN `BloodTypeId` BIGINT UNSIGNED NULL DEFAULT NULL AFTER `BloodPressure`;
ALTER TABLE `User` ADD CONSTRAINT FOREIGN KEY (BloodTypeId) REFERENCES `BloodType`(Id);


ALTER TABLE `User` 
ADD COLUMN `UserName` TEXT NULL AFTER `Code`,
ADD COLUMN `FullName` TEXT NULL AFTER `UserName`;


CREATE TABLE `ApiKey` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `UserId` BIGINT UNSIGNED NULL DEFAULT NULL,
  `OrganizationId` BIGINT UNSIGNED NULL DEFAULT NULL,
  `ApiKeyValue` VARCHAR(255) CHARACTER SET 'utf8mb4' COLLATE 'utf8mb4_unicode_ci' NOT NULL,
  `ExpiryDate` DATETIME NOT NULL,
  `IsActive` TINYINT(1) NOT NULL DEFAULT '1',
  `Status` INT NOT NULL DEFAULT '90',
  `CreateDate` DATETIME NULL DEFAULT now(),
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

alter table `ApiKey` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table `ApiKey` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table `ApiKey` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);
alter table `ApiKey` ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);
alter table `ApiKey` ADD CONSTRAINT FOREIGN KEY (OrganizationId) REFERENCES `Organization`(Id);


CREATE TABLE `ChatInfo` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Code` char(50) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL,
  `Title` text CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL,
  `Type` int NOT NULL,
  `Topic` int DEFAULT NULL,
  `Status` int NOT NULL DEFAULT '10',
  `CreateDate` datetime DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` bigint unsigned DEFAULT NULL,
  `UpdateDate` datetime DEFAULT NULL,
  `UpdateUser` bigint unsigned DEFAULT NULL,
  `DeleteDate` datetime DEFAULT NULL,
  `DeleteUser` bigint unsigned DEFAULT NULL,
  PRIMARY KEY (`Id`));

alter table ChatInfo ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table ChatInfo ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table ChatInfo ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `BotInfo` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Code` CHAR(50) NOT NULL,
  `Name` TEXT NULL,
  `AvatarUrl` TEXT NULL,
  `Status` INT NOT NULL DEFAULT '10',
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

alter table BotInfo ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table BotInfo ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table BotInfo ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);

CREATE TABLE `ChatMessage` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Code` CHAR(50) NOT NULL,
  `UserId` BIGINT UNSIGNED NULL,
  `BotInfoId` BIGINT UNSIGNED NULL,
  `MassageText` TEXT NULL,
  `MessageType` INT NOT NULL,
  `SenderType` INT NOT NULL,
  `HasAttachment` TINYINT NOT NULL,
  `IsRead` TINYINT NOT NULL,
  `ReplyToMessageId` BIGINT UNSIGNED NULL,
  `Status` INT NOT NULL DEFAULT 10,
  `ChatInfoId` BIGINT UNSIGNED NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

alter table ChatMessage ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table ChatMessage ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table ChatMessage ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);
alter table ChatMessage ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);
alter table ChatMessage ADD CONSTRAINT FOREIGN KEY (BotInfoId) REFERENCES `BotInfo`(Id);
alter table ChatMessage ADD CONSTRAINT FOREIGN KEY (ReplyToMessageId) REFERENCES `ChatMessage`(Id);
alter table ChatMessage ADD CONSTRAINT FOREIGN KEY (ChatInfoId) REFERENCES `ChatInfo`(Id);

CREATE TABLE `ChatParticipant` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `ChatInfoId` BIGINT UNSIGNED NOT NULL,
  `UserId` BIGINT UNSIGNED NULL,
  `BotInfoId` BIGINT UNSIGNED NULL,
  `Type` INT NOT NULL,
  `IsAdmin` TINYINT NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

alter table ChatParticipant ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table ChatParticipant ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table ChatParticipant ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);
alter table ChatParticipant ADD CONSTRAINT FOREIGN KEY (ChatInfoId) REFERENCES `ChatInfo`(Id);
alter table ChatParticipant ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);
alter table ChatParticipant ADD CONSTRAINT FOREIGN KEY (BotInfoId) REFERENCES `BotInfo`(Id);

CREATE TABLE `ChatAttachment` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `ChatMessageId` BIGINT UNSIGNED NOT NULL,
  `FileUrl` TEXT NULL,
  `FileType` INT NOT NULL,
  `FileName` TEXT NULL,
  `FileSize` BIGINT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

alter table ChatAttachment ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table ChatAttachment ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table ChatAttachment ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);
alter table ChatAttachment ADD CONSTRAINT FOREIGN KEY (ChatMessageId) REFERENCES `ChatMessage`(Id);


ALTER TABLE `ChatParticipant` 
ADD COLUMN `IsQuiet` TINYINT NOT NULL AFTER `Type`;

CREATE TABLE `Device` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `UserId` BIGINT UNSIGNED NOT NULL,
  `DeviceId` TEXT NOT NULL,
  `FirebaseToken` TEXT NULL,
  `SignalRConnectionId` TEXT NULL,
  `IsOnline` TINYINT NOT NULL,
  `LastOnlineDate` DATETIME NULL,
  `IsLogout` TINYINT NOT NULL,
  `LastLogoutDate` DATETIME NULL,
  `IsQuiet` TINYINT NULL,
  `Status` INT NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

alter table Device ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table Device ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table Device ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);
alter table Device ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);

CREATE TABLE `Notification` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `DeviceId` TEXT NOT NULL,
  `Title` TEXT NULL,
  `Body` TEXT NULL,
  `IsSuccess` TINYINT NOT NULL,
  `ErrorMessage` TEXT NULL,
  `SentDate` DATETIME NULL,
  `Status` INT NOT NULL,
  `CreateDate` DATETIME NULL DEFAULT now(),
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

alter table Notification ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table Notification ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table Notification ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


ALTER TABLE `ChatInfo` 
ADD COLUMN `SessionChatId` TEXT NULL AFTER `DeleteUser`;

-- V2.0

CREATE TABLE `TranslationLanguage` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Code` CHAR(50) NOT NULL,
  `Name` TEXT NOT NULL,
  `NativeName` TEXT NOT NULL,
  `OrderView` INT NULL,
  `Status` INT NOT NULL DEFAULT 10,
  `CreateDate` DATETIME NULL DEFAULT now(),
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

alter table `TranslationLanguage` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
alter table `TranslationLanguage` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
alter table `TranslationLanguage` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


CREATE TABLE `TranslationHistory` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Code` CHAR(50) NOT NULL,
  `UserId` BIGINT UNSIGNED NOT NULL,
  `FromLanguageId` BIGINT NULL,
  `ToLanguageId` BIGINT NULL,
  `OriginalText` TEXT NULL,
  `Context` TEXT NULL,
  `EmotionType` TEXT NULL,
  `TranslatedText` TEXT NULL,
  `ReverseTranslation` TEXT NULL,
  `AiReviewInsights` TEXT NULL,
  `Status` INT NULL DEFAULT 10,
  `CreateDate` DATETIME NULL DEFAULT now(),
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `TranslationHistory` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `TranslationHistory` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `TranslationHistory` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);
ALTER TABLE `TranslationHistory` ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);

INSERT INTO `TranslationLanguage` VALUES (1,'vi','Vietnamese','Tiếng Việt',2,10,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(2,'en','English','English',1,10,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(3,'zh-CN','Chinese (Simplified)','简体中文',3,10,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(4,'zh-TW','Chinese (Traditional)','繁體中文',4,10,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(5,'ja','Japanese','日本語',5,10,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(6,'ko','Korean','한국어',6,10,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(7,'th','Thai','ไทย',7,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(8,'id','Indonesian','Bahasa Indonesia',8,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(9,'ms','Malay','Bahasa Melayu',9,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(10,'tl','Filipino','Filipino',10,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(11,'fr','French','Français',11,10,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(12,'de','German','Deutsch',12,10,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(13,'es','Spanish','Español',13,10,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(14,'pt','Portuguese','Português',14,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(15,'it','Italian','Italiano',15,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(16,'ru','Russian','Русский',16,10,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(17,'ar','Arabic','العربية',17,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(18,'hi','Hindi','हिन्दी',18,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(19,'bn','Bengali','বাংলা',19,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(20,'ur','Urdu','اردو',20,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(21,'fa','Persian','فارسی',21,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(22,'tr','Turkish','Türkçe',22,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(23,'nl','Dutch','Nederlands',23,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(24,'sv','Swedish','Svenska',24,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(25,'no','Norwegian','Norsk',25,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(26,'da','Danish','Dansk',26,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(27,'fi','Finnish','Suomi',27,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(28,'pl','Polish','Polski',28,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(29,'cs','Czech','Čeština',29,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(30,'sk','Slovak','Slovenčina',30,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(31,'hu','Hungarian','Magyar',31,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(32,'ro','Romanian','Română',32,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(33,'bg','Bulgarian','Български',33,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(34,'hr','Croatian','Hrvatski',34,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(35,'sr','Serbian','Српски',35,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(36,'sl','Slovenian','Slovenščina',36,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(37,'et','Estonian','Eesti',37,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(38,'lv','Latvian','Latviešu',38,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(39,'lt','Lithuanian','Lietuvių',39,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL),(40,'mt','Maltese','Malti',40,190,'2025-07-16 10:27:37',NULL,NULL,NULL,NULL,NULL);

-- V2.1
CREATE TABLE `Friendship` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `UserId` BIGINT UNSIGNED NOT NULL,
  `FriendId` BIGINT UNSIGNED NOT NULL,
  `Status` INT NOT NULL DEFAULT 10,
  `CreateDate` DATETIME NULL DEFAULT now(),
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `Friendship` ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);
ALTER TABLE `Friendship` ADD CONSTRAINT FOREIGN KEY (FriendId) REFERENCES `User`(Id);
ALTER TABLE `Friendship` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `Friendship` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `Friendship` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);

CREATE TABLE `FriendRequest` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Code` CHAR(50) NOT NULL,
  `FromUserId` BIGINT UNSIGNED NOT NULL,
  `ToUserId` BIGINT UNSIGNED NOT NULL,
  `InviteStatus` INT NOT NULL,
  `InviteMessage` TEXT NULL,
  `InviteType` INT NOT NULL,
  `Status` INT NOT NULL DEFAULT 10,
  `CreateDate` DATETIME NULL DEFAULT now(),
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `FriendRequest` ADD CONSTRAINT FOREIGN KEY (FromUserId) REFERENCES `User`(Id);
ALTER TABLE `FriendRequest` ADD CONSTRAINT FOREIGN KEY (ToUserId) REFERENCES `User`(Id);
ALTER TABLE `FriendRequest` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `FriendRequest` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `FriendRequest` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);

CREATE TABLE `FriendshipHistory` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `UserId` BIGINT UNSIGNED NOT NULL,
  `FriendId` BIGINT UNSIGNED NOT NULL,
  `Action` INT NOT NULL,
  `Status` INT NOT NULL DEFAULT 10,
  `CreateDate` DATETIME NULL DEFAULT now(),
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `FriendshipHistory` ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);
ALTER TABLE `FriendshipHistory` ADD CONSTRAINT FOREIGN KEY (FriendId) REFERENCES `User`(Id);
ALTER TABLE `FriendshipHistory` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `FriendshipHistory` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `FriendshipHistory` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


ALTER TABLE `ChatParticipant` 
ADD COLUMN `LastReadMessageId` BIGINT UNSIGNED NULL AFTER `BotInfoId`,
ADD COLUMN `Role` INT NULL AFTER `IsQuiet`,
ADD COLUMN `Status` INT NOT NULL DEFAULT 10 AFTER `IsAdmin`;

ALTER TABLE `ChatParticipant` ADD CONSTRAINT FOREIGN KEY (LastReadMessageId) REFERENCES `ChatMessage`(Id);


ALTER TABLE `ChatInfo` 
ADD COLUMN `LastMessageId` BIGINT UNSIGNED NULL AFTER `Topic`;

ALTER TABLE `ChatInfo` ADD CONSTRAINT FOREIGN KEY (LastMessageId) REFERENCES `ChatMessage`(Id);


CREATE TABLE `ReactionType` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `Code` CHAR(50) NOT NULL,
  `Name` VARCHAR(255) NOT NULL,
  `Emoji` VARCHAR(50) NOT NULL,
  `OrderView` INT NULL DEFAULT 0,
  `Status` INT NOT NULL DEFAULT 10,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `ReactionType` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `ReactionType` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `ReactionType` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);


INSERT INTO `ReactionType` (`Code`, `Name`, `Emoji`, `OrderView`, `Status`) VALUES
('like', 'Like', '👍', 1, 10),
('love', 'Love', '❤️', 2, 10),
('laugh', 'Laugh', '😂', 3, 10),
('wow', 'Wow', '😮', 4, 10),
('sad', 'Sad', '😢', 5, 10),
('angry', 'Angry', '😠', 6, 10),
('care', 'Care', '🤗', 7, 10);


CREATE TABLE `ChatMessageReaction` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `ChatMessageId` BIGINT UNSIGNED NOT NULL,
  `UserId` BIGINT UNSIGNED NOT NULL,
  `ReactionTypeId` BIGINT UNSIGNED NOT NULL,
  `Status` INT NOT NULL DEFAULT 10,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

Alter table `ChatMessageReaction` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
Alter table `ChatMessageReaction` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
Alter table `ChatMessageReaction` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);
Alter table `ChatMessageReaction` ADD CONSTRAINT FOREIGN KEY (ChatMessageId) REFERENCES `ChatMessage`(Id);
Alter table `ChatMessageReaction` ADD CONSTRAINT FOREIGN KEY (ReactionTypeId) REFERENCES `ReactionType`(Id);
Alter table `ChatMessageReaction` ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);


ALTER TABLE `ChatMessage` 
ADD COLUMN `IsRevoked` TINYINT NOT NULL DEFAULT 0 AFTER `Status`;

-- V2.2 
ALTER TABLE `ChatInfo` 
ADD COLUMN `AvatarRoomChat` TEXT NULL AFTER `Title`;

ALTER TABLE `ChatMessage` 
ADD COLUMN `IsEdited` TINYINT NOT NULL DEFAULT 0 AFTER `IsRevoked`;

ALTER TABLE `ChatParticipant` 
ADD COLUMN `UnreadCount` BIGINT NULL DEFAULT 0 AFTER `LastReadMessageId`;

ALTER TABLE `ChatMessage` 
CHANGE COLUMN `MassageText` `MessageText` TEXT NULL DEFAULT NULL ;

ALTER TABLE `Notification` 
ADD COLUMN `UserId` BIGINT UNSIGNED NOT NULL AFTER `Id`,
ADD COLUMN `DeviceToken` TEXT NOT NULL AFTER `DeviceId`,
ADD COLUMN `NotificationType` INT NOT NULL AFTER `DeviceToken`,
ADD COLUMN `ImageUrl` TEXT NULL AFTER `Body`,
ADD COLUMN `Data` JSON NULL AFTER `ImageUrl`,
ADD COLUMN `AttemptCount` INT NOT NULL DEFAULT 0 AFTER `IsSuccess`,
ADD COLUMN `ErrorCode` VARCHAR(100) NULL AFTER `AttemptCount`;

ALTER TABLE `Notification` ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);

ALTER TABLE `Notification` 
RENAME TO  `NotificationHistory` ;

-- V2.3
CREATE TABLE `S3FileInfo` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `UserId` BIGINT UNSIGNED NOT NULL,
  `ChatMessageId` BIGINT UNSIGNED NULL,
  `S3BucketName` VARCHAR(255) NOT NULL,
  `S3Key` VARCHAR(500) NOT NULL,
  `S3Region` VARCHAR(100) NULL,
  `FileType` VARCHAR(100) NULL,
  `FileSize` BIGINT NULL,
  `FileName` VARCHAR(255) NULL,
  `IsPublic` TINYINT NOT NULL DEFAULT 0,
  `Status` INT NOT NULL DEFAULT 10,
  `CreateDate` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

ALTER TABLE `S3FileInfo` ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id) ON DELETE CASCADE;
ALTER TABLE `S3FileInfo` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id) ON DELETE CASCADE;
ALTER TABLE `S3FileInfo` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id) ON DELETE CASCADE;
ALTER TABLE `S3FileInfo` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id) ON DELETE CASCADE;
ALTER TABLE `S3FileInfo` ADD CONSTRAINT FOREIGN KEY (ChatMessageId) REFERENCES `ChatMessage`(Id) ON DELETE CASCADE;

-- V2.4
CREATE TABLE `MenuTranslationHistory` (
  `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `UserId` BIGINT UNSIGNED NOT NULL,
  `FileInfoId` BIGINT UNSIGNED NOT NULL,
  `Status` INT NULL DEFAULT 10,
  `CreateDate` DATETIME NULL DEFAULT now(),
  `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `UpdateDate` DATETIME NULL DEFAULT NULL,
  `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  `DeleteDate` DATETIME NULL DEFAULT NULL,
  `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
  PRIMARY KEY (`Id`));

CREATE TABLE `Food` (
    `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    `HistoryId` BIGINT UNSIGNED NOT NULL,
    `ImageUrl` TEXT NOT NULL,
    `Name` VARCHAR(150) NOT NULL,
    `Price` DECIMAL(20,2) NULL,
    `Description` TEXT NULL,
    `Calories` DECIMAL(5,2) NULL,
    `Fat` DECIMAL(5,2) NULL,
    `Carbohydrates` DECIMAL(5,2) NULL,
    `Fiber` DECIMAL(5,2) NULL,
    `Sugar` DECIMAL(5,2) NULL,
    `Status` INT NULL DEFAULT 10,
    `CreateDate` DATETIME NULL DEFAULT now(),
    `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
    `UpdateDate` DATETIME NULL DEFAULT NULL,
    `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
    `DeleteDate` DATETIME NULL DEFAULT NULL,
    `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
    PRIMARY KEY (`Id`));

CREATE TABLE `FoodComponent` (
    `Id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    `FoodId` BIGINT UNSIGNED NOT NULL,
    `FileInfoId` BIGINT UNSIGNED NULL,
    `Name` VARCHAR(250) NOT NULL,
    `Status` INT NULL DEFAULT 10,
    `CreateDate` DATETIME NULL DEFAULT now(),
    `CreateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
    `UpdateDate` DATETIME NULL DEFAULT NULL,
    `UpdateUser` BIGINT UNSIGNED NULL DEFAULT NULL,
    `DeleteDate` DATETIME NULL DEFAULT NULL,
    `DeleteUser` BIGINT UNSIGNED NULL DEFAULT NULL,
    PRIMARY KEY (`Id`));

ALTER TABLE `MenuTranslationHistory` ADD CONSTRAINT FOREIGN KEY (UserId) REFERENCES `User`(Id);
ALTER TABLE `MenuTranslationHistory` ADD CONSTRAINT FOREIGN KEY (FileInfoId) REFERENCES `S3FileInfo`(Id);
ALTER TABLE `MenuTranslationHistory` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `MenuTranslationHistory` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `MenuTranslationHistory` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);

ALTER TABLE `Food` ADD CONSTRAINT FOREIGN KEY (HistoryId) REFERENCES `MenuTranslationHistory`(Id);
ALTER TABLE `Food` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `Food` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `Food` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);

ALTER TABLE `FoodComponent` ADD CONSTRAINT FOREIGN KEY (FoodId) REFERENCES `Food`(Id);
ALTER TABLE `FoodComponent` ADD CONSTRAINT FOREIGN KEY (FileInfoId) REFERENCES `S3FileInfo`(Id);
ALTER TABLE `FoodComponent` ADD CONSTRAINT FOREIGN KEY (CreateUser) REFERENCES `User`(Id);
ALTER TABLE `FoodComponent` ADD CONSTRAINT FOREIGN KEY (UpdateUser) REFERENCES `User`(Id);
ALTER TABLE `FoodComponent` ADD CONSTRAINT FOREIGN KEY (DeleteUser) REFERENCES `User`(Id);