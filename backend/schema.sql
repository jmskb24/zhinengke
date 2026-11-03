-- Unified mall/customer-service database bootstrap

-- Generated from the mini-program and admin handoff checklists.

CREATE DATABASE IF NOT EXISTS customer_service CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

USE customer_service;

SET NAMES utf8mb4;

SET FOREIGN_KEY_CHECKS=0;

CREATE TABLE IF NOT EXISTS mall_user_level (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  name VARCHAR(64) NOT NULL,
  level_no INT NOT NULL,
  icon_url VARCHAR(500) NULL,
  growth_min INT NOT NULL DEFAULT 0,
  growth_max INT NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  sort INT NOT NULL DEFAULT 0,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_user_level_1 (level_no)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_region (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  code VARCHAR(32) NOT NULL,
  parent_code VARCHAR(32) NULL,
  name VARCHAR(100) NOT NULL,
  level TINYINT NOT NULL DEFAULT 1,
  sort INT NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  PRIMARY KEY (id),
  UNIQUE KEY uk_region_1 (code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_file (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  file_key VARCHAR(128) NOT NULL,
  original_name VARCHAR(255) NULL,
  storage_type VARCHAR(32) NOT NULL DEFAULT 'LOCAL',
  url VARCHAR(1000) NOT NULL,
  mime_type VARCHAR(128) NULL,
  size_bytes BIGINT UNSIGNED NULL,
  sha256 CHAR(64) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_file_1 (file_key)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_admin_user (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  username VARCHAR(64) NOT NULL,
  password_hash VARCHAR(255) NOT NULL,
  display_name VARCHAR(100) NOT NULL,
  avatar_file_id BIGINT UNSIGNED NULL,
  mobile VARCHAR(32) NULL,
  email VARCHAR(128) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  last_login_at DATETIME(3) NULL,
  password_changed_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_admin_user_1 (username),
  KEY idx_admin_user_avatar_file_id (avatar_file_id),
  CONSTRAINT fk_admin_user_avatar_file_id FOREIGN KEY (avatar_file_id) REFERENCES mall_file (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_admin_role (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  role_code VARCHAR(64) NOT NULL,
  role_name VARCHAR(100) NOT NULL,
  description VARCHAR(500) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_admin_role_1 (role_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_admin_permission (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  permission_code VARCHAR(128) NOT NULL,
  permission_name VARCHAR(100) NOT NULL,
  permission_type VARCHAR(20) NOT NULL,
  parent_id BIGINT UNSIGNED NULL,
  resource_key VARCHAR(255) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  sort INT NOT NULL DEFAULT 0,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_admin_permission_1 (permission_code),
  KEY idx_admin_permission_parent_id (parent_id),
  CONSTRAINT fk_admin_permission_parent_id FOREIGN KEY (parent_id) REFERENCES mall_admin_permission (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_admin_user_role (
  admin_user_id BIGINT UNSIGNED NOT NULL,
  role_id BIGINT UNSIGNED NOT NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (admin_user_id,role_id),
  KEY idx_admin_user_role_admin_user_id (admin_user_id),
  KEY idx_admin_user_role_role_id (role_id),
  CONSTRAINT fk_admin_user_role_admin_user_id FOREIGN KEY (admin_user_id) REFERENCES mall_admin_user (id),
  CONSTRAINT fk_admin_user_role_role_id FOREIGN KEY (role_id) REFERENCES mall_admin_role (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_admin_role_permission (
  role_id BIGINT UNSIGNED NOT NULL,
  permission_id BIGINT UNSIGNED NOT NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (role_id,permission_id),
  KEY idx_admin_role_permission_role_id (role_id),
  KEY idx_admin_role_permission_permission_id (permission_id),
  CONSTRAINT fk_admin_role_permission_role_id FOREIGN KEY (role_id) REFERENCES mall_admin_role (id),
  CONSTRAINT fk_admin_role_permission_permission_id FOREIGN KEY (permission_id) REFERENCES mall_admin_permission (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_user (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  nickname VARCHAR(100) NOT NULL,
  avatar_file_id BIGINT UNSIGNED NULL,
  avatar_url VARCHAR(1000) NULL,
  mobile VARCHAR(32) NULL,
  gender TINYINT NOT NULL DEFAULT 0,
  level_id BIGINT UNSIGNED NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  last_login_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_user_1 (mobile),
  KEY idx_user_avatar_file_id (avatar_file_id),
  KEY idx_user_level_id (level_id),
  CONSTRAINT fk_user_avatar_file_id FOREIGN KEY (avatar_file_id) REFERENCES mall_file (id),
  CONSTRAINT fk_user_level_id FOREIGN KEY (level_id) REFERENCES mall_user_level (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_user_auth (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  user_id BIGINT UNSIGNED NOT NULL,
  provider VARCHAR(32) NOT NULL,
  openid VARCHAR(128) NOT NULL,
  unionid VARCHAR(128) NULL,
  session_key_ciphertext VARBINARY(1024) NULL,
  last_login_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_user_auth_1 (provider,openid),
  KEY idx_user_auth_user_id (user_id),
  CONSTRAINT fk_user_auth_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_user_address (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  user_id BIGINT UNSIGNED NOT NULL,
  receiver_name VARCHAR(100) NOT NULL,
  receiver_mobile VARCHAR(32) NOT NULL,
  province_code VARCHAR(32) NULL,
  city_code VARCHAR(32) NULL,
  district_code VARCHAR(32) NULL,
  street_code VARCHAR(32) NULL,
  area_name VARCHAR(255) NULL,
  detail_address VARCHAR(500) NOT NULL,
  is_default TINYINT(1) NOT NULL DEFAULT 0,
  tag VARCHAR(32) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_user_address_user_id (user_id),
  CONSTRAINT fk_user_address_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_kefu_group (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  group_code VARCHAR(64) NOT NULL,
  group_name VARCHAR(100) NOT NULL,
  leader_agent_id BIGINT UNSIGNED NULL,
  description VARCHAR(500) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  sort INT NOT NULL DEFAULT 0,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_kefu_group_1 (group_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_kefu_agent (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  admin_user_id BIGINT UNSIGNED NULL,
  display_name VARCHAR(100) NOT NULL,
  avatar_file_id BIGINT UNSIGNED NULL,
  agent_type VARCHAR(20) NOT NULL DEFAULT 'HUMAN',
  presence_status VARCHAR(20) NOT NULL DEFAULT 'OFFLINE',
  max_session_count INT NOT NULL DEFAULT 10,
  sort INT NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_kefu_agent_1 (admin_user_id),
  KEY idx_kefu_agent_admin_user_id (admin_user_id),
  KEY idx_kefu_agent_avatar_file_id (avatar_file_id),
  CONSTRAINT fk_kefu_agent_admin_user_id FOREIGN KEY (admin_user_id) REFERENCES mall_admin_user (id),
  CONSTRAINT fk_kefu_agent_avatar_file_id FOREIGN KEY (avatar_file_id) REFERENCES mall_file (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_kefu_agent_group (
  agent_id BIGINT UNSIGNED NOT NULL,
  group_id BIGINT UNSIGNED NOT NULL,
  is_primary TINYINT(1) NOT NULL DEFAULT 0,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (agent_id,group_id),
  KEY idx_kefu_agent_group_agent_id (agent_id),
  KEY idx_kefu_agent_group_group_id (group_id),
  CONSTRAINT fk_kefu_agent_group_agent_id FOREIGN KEY (agent_id) REFERENCES mall_kefu_agent (id),
  CONSTRAINT fk_kefu_agent_group_group_id FOREIGN KEY (group_id) REFERENCES mall_kefu_group (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_kefu_agent_status_log (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  agent_id BIGINT UNSIGNED NOT NULL,
  from_status VARCHAR(20) NULL,
  to_status VARCHAR(20) NOT NULL,
  operator_id BIGINT UNSIGNED NULL,
  remark VARCHAR(500) NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  KEY idx_kefu_agent_status_log_agent_id (agent_id),
  CONSTRAINT fk_kefu_agent_status_log_agent_id FOREIGN KEY (agent_id) REFERENCES mall_kefu_agent (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_category (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  parent_id BIGINT UNSIGNED NULL,
  name VARCHAR(100) NOT NULL,
  icon_url VARCHAR(1000) NULL,
  sort INT NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_category_parent_id (parent_id),
  CONSTRAINT fk_category_parent_id FOREIGN KEY (parent_id) REFERENCES mall_category (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_brand (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  name VARCHAR(100) NOT NULL,
  logo_url VARCHAR(1000) NULL,
  description VARCHAR(500) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  sort INT NOT NULL DEFAULT 0,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_product_spu (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  category_id BIGINT UNSIGNED NOT NULL,
  brand_id BIGINT UNSIGNED NULL,
  spu_no VARCHAR(64) NOT NULL,
  name VARCHAR(255) NOT NULL,
  subtitle VARCHAR(500) NULL,
  detail_html MEDIUMTEXT NULL,
  main_image_url VARCHAR(1000) NULL,
  min_price DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  max_price DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  status VARCHAR(20) NOT NULL DEFAULT 'DRAFT',
  sort INT NOT NULL DEFAULT 0,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_product_spu_1 (spu_no),
  KEY idx_product_spu_category_id (category_id),
  KEY idx_product_spu_brand_id (brand_id),
  CONSTRAINT fk_product_spu_category_id FOREIGN KEY (category_id) REFERENCES mall_category (id),
  CONSTRAINT fk_product_spu_brand_id FOREIGN KEY (brand_id) REFERENCES mall_brand (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_product_sku (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  spu_id BIGINT UNSIGNED NOT NULL,
  sku_no VARCHAR(64) NOT NULL,
  name VARCHAR(255) NOT NULL,
  spec_values_json JSON NULL,
  image_url VARCHAR(1000) NULL,
  sale_price DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  original_price DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  cost_price DECIMAL(18,2) NULL,
  weight DECIMAL(10,3) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_product_sku_1 (sku_no),
  KEY idx_product_sku_spu_id (spu_id),
  CONSTRAINT fk_product_sku_spu_id FOREIGN KEY (spu_id) REFERENCES mall_product_spu (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_product_sku_stock (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  sku_id BIGINT UNSIGNED NOT NULL,
  available_stock INT NOT NULL DEFAULT 0,
  locked_stock INT NOT NULL DEFAULT 0,
  sold_stock INT NOT NULL DEFAULT 0,
  warning_stock INT NOT NULL DEFAULT 0,
  version INT NOT NULL DEFAULT 0,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_product_sku_stock_1 (sku_id),
  KEY idx_product_sku_stock_sku_id (sku_id),
  CONSTRAINT fk_product_sku_stock_sku_id FOREIGN KEY (sku_id) REFERENCES mall_product_sku (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_product_image (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  spu_id BIGINT UNSIGNED NOT NULL,
  sku_id BIGINT UNSIGNED NULL,
  file_id BIGINT UNSIGNED NULL,
  image_url VARCHAR(1000) NOT NULL,
  image_type VARCHAR(20) NOT NULL DEFAULT 'DETAIL',
  sort INT NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_product_image_spu_id (spu_id),
  KEY idx_product_image_sku_id (sku_id),
  KEY idx_product_image_file_id (file_id),
  CONSTRAINT fk_product_image_spu_id FOREIGN KEY (spu_id) REFERENCES mall_product_spu (id),
  CONSTRAINT fk_product_image_sku_id FOREIGN KEY (sku_id) REFERENCES mall_product_sku (id),
  CONSTRAINT fk_product_image_file_id FOREIGN KEY (file_id) REFERENCES mall_file (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_product_spec (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  spu_id BIGINT UNSIGNED NOT NULL,
  name VARCHAR(100) NOT NULL,
  sort INT NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_product_spec_spu_id (spu_id),
  CONSTRAINT fk_product_spec_spu_id FOREIGN KEY (spu_id) REFERENCES mall_product_spu (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_product_spec_value (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  spec_id BIGINT UNSIGNED NOT NULL,
  value VARCHAR(100) NOT NULL,
  sort INT NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_product_spec_value_1 (spec_id,value),
  KEY idx_product_spec_value_spec_id (spec_id),
  CONSTRAINT fk_product_spec_value_spec_id FOREIGN KEY (spec_id) REFERENCES mall_product_spec (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_product_sku_spec_value (
  sku_id BIGINT UNSIGNED NOT NULL,
  spec_value_id BIGINT UNSIGNED NOT NULL,
  PRIMARY KEY (sku_id,spec_value_id),
  KEY idx_product_sku_spec_value_sku_id (sku_id),
  KEY idx_product_sku_spec_value_spec_value_id (spec_value_id),
  CONSTRAINT fk_product_sku_spec_value_sku_id FOREIGN KEY (sku_id) REFERENCES mall_product_sku (id),
  CONSTRAINT fk_product_sku_spec_value_spec_value_id FOREIGN KEY (spec_value_id) REFERENCES mall_product_spec_value (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_pay_channel (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  channel_code VARCHAR(64) NOT NULL,
  channel_name VARCHAR(100) NOT NULL,
  app_id VARCHAR(128) NULL,
  sort INT NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'DISABLED',
  config_ciphertext VARBINARY(4096) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_pay_channel_1 (channel_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_pay_order (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  pay_no VARCHAR(64) NOT NULL,
  user_id BIGINT UNSIGNED NOT NULL,
  biz_type VARCHAR(32) NOT NULL,
  biz_id BIGINT UNSIGNED NOT NULL,
  amount DECIMAL(18,2) NOT NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  expire_at DATETIME(3) NULL,
  paid_at DATETIME(3) NULL,
  channel_code VARCHAR(64) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_pay_order_1 (pay_no),
  UNIQUE KEY uk_pay_order_2 (biz_type,biz_id),
  KEY idx_pay_order_user_id (user_id),
  KEY idx_pay_order_channel_code (channel_code),
  CONSTRAINT fk_pay_order_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id),
  CONSTRAINT fk_pay_order_channel_code FOREIGN KEY (channel_code) REFERENCES mall_pay_channel (channel_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_order (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  order_no VARCHAR(64) NOT NULL,
  user_id BIGINT UNSIGNED NOT NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'UNPAID',
  pay_status VARCHAR(20) NOT NULL DEFAULT 'UNPAID',
  delivery_status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  after_sale_status VARCHAR(20) NOT NULL DEFAULT 'NONE',
  delivery_type VARCHAR(20) NOT NULL DEFAULT 'EXPRESS',
  total_amount DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  discount_amount DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  coupon_discount_amount DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  shipping_fee DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  pay_amount DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  refund_amount DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  pay_order_id BIGINT UNSIGNED NULL,
  coupon_id BIGINT UNSIGNED NULL,
  remark VARCHAR(500) NULL,
  pay_expire_at DATETIME(3) NULL,
  paid_at DATETIME(3) NULL,
  shipped_at DATETIME(3) NULL,
  received_at DATETIME(3) NULL,
  cancelled_at DATETIME(3) NULL,
  completed_at DATETIME(3) NULL,
  after_sale_id BIGINT UNSIGNED NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_order_1 (order_no),
  KEY idx_order_user_id (user_id),
  CONSTRAINT fk_order_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_order_item (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  order_id BIGINT UNSIGNED NOT NULL,
  spu_id BIGINT UNSIGNED NULL,
  sku_id BIGINT UNSIGNED NULL,
  spu_name VARCHAR(255) NOT NULL,
  sku_name VARCHAR(255) NULL,
  sku_properties_json JSON NULL,
  pic_url VARCHAR(1000) NULL,
  unit_price DECIMAL(18,2) NOT NULL,
  original_price DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  quantity INT NOT NULL,
  item_amount DECIMAL(18,2) NOT NULL,
  refunded_amount DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  comment_status VARCHAR(20) NOT NULL DEFAULT 'UNCOMMENTED',
  after_sale_status VARCHAR(20) NOT NULL DEFAULT 'NONE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_order_item_order_id (order_id),
  KEY idx_order_item_spu_id (spu_id),
  KEY idx_order_item_sku_id (sku_id),
  CONSTRAINT fk_order_item_order_id FOREIGN KEY (order_id) REFERENCES mall_order (id),
  CONSTRAINT fk_order_item_spu_id FOREIGN KEY (spu_id) REFERENCES mall_product_spu (id),
  CONSTRAINT fk_order_item_sku_id FOREIGN KEY (sku_id) REFERENCES mall_product_sku (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_order_receiver (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  order_id BIGINT UNSIGNED NOT NULL,
  receiver_name VARCHAR(100) NOT NULL,
  receiver_mobile VARCHAR(32) NOT NULL,
  province_code VARCHAR(32) NULL,
  city_code VARCHAR(32) NULL,
  district_code VARCHAR(32) NULL,
  area_name VARCHAR(255) NULL,
  detail_address VARCHAR(500) NOT NULL,
  address_json JSON NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_order_receiver_1 (order_id),
  KEY idx_order_receiver_order_id (order_id),
  CONSTRAINT fk_order_receiver_order_id FOREIGN KEY (order_id) REFERENCES mall_order (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_order_status_log (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  order_id BIGINT UNSIGNED NOT NULL,
  from_status VARCHAR(20) NULL,
  to_status VARCHAR(20) NOT NULL,
  operator_type VARCHAR(20) NOT NULL,
  operator_id BIGINT UNSIGNED NULL,
  remark VARCHAR(500) NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  KEY idx_order_status_log_order_id (order_id),
  CONSTRAINT fk_order_status_log_order_id FOREIGN KEY (order_id) REFERENCES mall_order (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_order_invoice (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  order_id BIGINT UNSIGNED NOT NULL,
  invoice_type VARCHAR(20) NOT NULL DEFAULT 'NONE',
  title_type VARCHAR(20) NULL,
  title VARCHAR(255) NULL,
  tax_no VARCHAR(64) NULL,
  email VARCHAR(128) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  issued_at DATETIME(3) NULL,
  file_id BIGINT UNSIGNED NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_order_invoice_1 (order_id),
  KEY idx_order_invoice_order_id (order_id),
  KEY idx_order_invoice_file_id (file_id),
  CONSTRAINT fk_order_invoice_order_id FOREIGN KEY (order_id) REFERENCES mall_order (id),
  CONSTRAINT fk_order_invoice_file_id FOREIGN KEY (file_id) REFERENCES mall_file (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_delivery_company (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  code VARCHAR(64) NOT NULL,
  name VARCHAR(100) NOT NULL,
  logo_url VARCHAR(1000) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_delivery_company_1 (code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_pickup_store (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  name VARCHAR(100) NOT NULL,
  contact_name VARCHAR(100) NULL,
  contact_mobile VARCHAR(32) NULL,
  province_code VARCHAR(32) NULL,
  city_code VARCHAR(32) NULL,
  district_code VARCHAR(32) NULL,
  detail_address VARCHAR(500) NOT NULL,
  longitude DECIMAL(10,6) NULL,
  latitude DECIMAL(10,6) NULL,
  business_hours VARCHAR(255) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_order_shipment (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  order_id BIGINT UNSIGNED NOT NULL,
  shipment_no VARCHAR(64) NOT NULL,
  company_id BIGINT UNSIGNED NULL,
  tracking_no VARCHAR(128) NULL,
  pickup_store_id BIGINT UNSIGNED NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  shipped_at DATETIME(3) NULL,
  received_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_order_shipment_1 (shipment_no),
  KEY idx_order_shipment_order_id (order_id),
  KEY idx_order_shipment_company_id (company_id),
  KEY idx_order_shipment_pickup_store_id (pickup_store_id),
  CONSTRAINT fk_order_shipment_order_id FOREIGN KEY (order_id) REFERENCES mall_order (id),
  CONSTRAINT fk_order_shipment_company_id FOREIGN KEY (company_id) REFERENCES mall_delivery_company (id),
  CONSTRAINT fk_order_shipment_pickup_store_id FOREIGN KEY (pickup_store_id) REFERENCES mall_pickup_store (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_logistics_trace (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  shipment_id BIGINT UNSIGNED NOT NULL,
  accept_time DATETIME(3) NULL,
  accept_station VARCHAR(500) NULL,
  status VARCHAR(32) NULL,
  raw_json JSON NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  KEY idx_logistics_trace_shipment_id (shipment_id),
  CONSTRAINT fk_logistics_trace_shipment_id FOREIGN KEY (shipment_id) REFERENCES mall_order_shipment (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_after_sale (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  after_sale_no VARCHAR(64) NOT NULL,
  order_id BIGINT UNSIGNED NOT NULL,
  user_id BIGINT UNSIGNED NOT NULL,
  type VARCHAR(20) NOT NULL,
  reason VARCHAR(255) NULL,
  description TEXT NULL,
  refund_method VARCHAR(32) NULL,
  refund_amount DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  status VARCHAR(24) NOT NULL DEFAULT 'APPLYING',
  audit_reason VARCHAR(500) NULL,
  apply_at DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  audit_at DATETIME(3) NULL,
  completed_at DATETIME(3) NULL,
  cancelled_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_after_sale_1 (after_sale_no),
  KEY idx_after_sale_order_id (order_id),
  KEY idx_after_sale_user_id (user_id),
  CONSTRAINT fk_after_sale_order_id FOREIGN KEY (order_id) REFERENCES mall_order (id),
  CONSTRAINT fk_after_sale_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_after_sale_item (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  after_sale_id BIGINT UNSIGNED NOT NULL,
  order_item_id BIGINT UNSIGNED NOT NULL,
  sku_id BIGINT UNSIGNED NULL,
  quantity INT NOT NULL,
  refund_amount DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  item_snapshot_json JSON NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_after_sale_item_after_sale_id (after_sale_id),
  KEY idx_after_sale_item_order_item_id (order_item_id),
  KEY idx_after_sale_item_sku_id (sku_id),
  CONSTRAINT fk_after_sale_item_after_sale_id FOREIGN KEY (after_sale_id) REFERENCES mall_after_sale (id),
  CONSTRAINT fk_after_sale_item_order_item_id FOREIGN KEY (order_item_id) REFERENCES mall_order_item (id),
  CONSTRAINT fk_after_sale_item_sku_id FOREIGN KEY (sku_id) REFERENCES mall_product_sku (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_after_sale_log (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  after_sale_id BIGINT UNSIGNED NOT NULL,
  from_status VARCHAR(24) NULL,
  to_status VARCHAR(24) NOT NULL,
  operator_type VARCHAR(20) NOT NULL,
  operator_id BIGINT UNSIGNED NULL,
  remark VARCHAR(500) NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  KEY idx_after_sale_log_after_sale_id (after_sale_id),
  CONSTRAINT fk_after_sale_log_after_sale_id FOREIGN KEY (after_sale_id) REFERENCES mall_after_sale (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_after_sale_evidence (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  after_sale_id BIGINT UNSIGNED NOT NULL,
  file_id BIGINT UNSIGNED NULL,
  url VARCHAR(1000) NULL,
  evidence_type VARCHAR(32) NULL,
  sort INT NOT NULL DEFAULT 0,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  KEY idx_after_sale_evidence_after_sale_id (after_sale_id),
  KEY idx_after_sale_evidence_file_id (file_id),
  CONSTRAINT fk_after_sale_evidence_after_sale_id FOREIGN KEY (after_sale_id) REFERENCES mall_after_sale (id),
  CONSTRAINT fk_after_sale_evidence_file_id FOREIGN KEY (file_id) REFERENCES mall_file (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_after_sale_logistics (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  after_sale_id BIGINT UNSIGNED NOT NULL,
  company_id BIGINT UNSIGNED NULL,
  tracking_no VARCHAR(128) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  submitted_at DATETIME(3) NULL,
  received_at DATETIME(3) NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  KEY idx_after_sale_logistics_after_sale_id (after_sale_id),
  KEY idx_after_sale_logistics_company_id (company_id),
  CONSTRAINT fk_after_sale_logistics_after_sale_id FOREIGN KEY (after_sale_id) REFERENCES mall_after_sale (id),
  CONSTRAINT fk_after_sale_logistics_company_id FOREIGN KEY (company_id) REFERENCES mall_delivery_company (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_pay_transaction (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  pay_order_id BIGINT UNSIGNED NOT NULL,
  channel_code VARCHAR(64) NOT NULL,
  out_trade_no VARCHAR(128) NOT NULL,
  channel_trade_no VARCHAR(128) NULL,
  amount DECIMAL(18,2) NOT NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  request_json JSON NULL,
  response_json JSON NULL,
  paid_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_pay_transaction_1 (out_trade_no),
  KEY idx_pay_transaction_pay_order_id (pay_order_id),
  KEY idx_pay_transaction_channel_code (channel_code),
  CONSTRAINT fk_pay_transaction_pay_order_id FOREIGN KEY (pay_order_id) REFERENCES mall_pay_order (id),
  CONSTRAINT fk_pay_transaction_channel_code FOREIGN KEY (channel_code) REFERENCES mall_pay_channel (channel_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_pay_refund (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  refund_no VARCHAR(64) NOT NULL,
  pay_order_id BIGINT UNSIGNED NOT NULL,
  order_id BIGINT UNSIGNED NULL,
  after_sale_id BIGINT UNSIGNED NULL,
  refund_amount DECIMAL(18,2) NOT NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  channel_refund_no VARCHAR(128) NULL,
  reason VARCHAR(500) NULL,
  success_at DATETIME(3) NULL,
  response_json JSON NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_pay_refund_1 (refund_no),
  KEY idx_pay_refund_pay_order_id (pay_order_id),
  KEY idx_pay_refund_order_id (order_id),
  KEY idx_pay_refund_after_sale_id (after_sale_id),
  CONSTRAINT fk_pay_refund_pay_order_id FOREIGN KEY (pay_order_id) REFERENCES mall_pay_order (id),
  CONSTRAINT fk_pay_refund_order_id FOREIGN KEY (order_id) REFERENCES mall_order (id),
  CONSTRAINT fk_pay_refund_after_sale_id FOREIGN KEY (after_sale_id) REFERENCES mall_after_sale (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_wallet (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  user_id BIGINT UNSIGNED NOT NULL,
  balance DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  freeze_balance DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  version INT NOT NULL DEFAULT 0,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_wallet_1 (user_id),
  KEY idx_wallet_user_id (user_id),
  CONSTRAINT fk_wallet_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_wallet_transaction (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  wallet_id BIGINT UNSIGNED NOT NULL,
  user_id BIGINT UNSIGNED NOT NULL,
  biz_type VARCHAR(32) NOT NULL,
  biz_id BIGINT UNSIGNED NULL,
  direction VARCHAR(16) NOT NULL,
  amount DECIMAL(18,2) NOT NULL,
  balance_before DECIMAL(18,2) NOT NULL,
  balance_after DECIMAL(18,2) NOT NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'SUCCESS',
  remark VARCHAR(500) NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_wallet_transaction_1 (biz_type,biz_id),
  KEY idx_wallet_transaction_wallet_id (wallet_id),
  KEY idx_wallet_transaction_user_id (user_id),
  CONSTRAINT fk_wallet_transaction_wallet_id FOREIGN KEY (wallet_id) REFERENCES mall_wallet (id),
  CONSTRAINT fk_wallet_transaction_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_point_transaction (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  user_id BIGINT UNSIGNED NOT NULL,
  biz_type VARCHAR(32) NOT NULL,
  biz_id BIGINT UNSIGNED NULL,
  direction VARCHAR(16) NOT NULL,
  points INT NOT NULL,
  balance_before INT NOT NULL,
  balance_after INT NOT NULL,
  remark VARCHAR(500) NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_point_transaction_1 (biz_type,biz_id),
  KEY idx_point_transaction_user_id (user_id),
  CONSTRAINT fk_point_transaction_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_kefu_session (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  conversation_id VARCHAR(64) NOT NULL,
  user_id BIGINT UNSIGNED NOT NULL,
  channel VARCHAR(32) NOT NULL DEFAULT 'wechat_mini_program',
  service_mode VARCHAR(20) NOT NULL DEFAULT 'ONLINE_ROBOT',
  status VARCHAR(20) NOT NULL DEFAULT 'open',
  agent_id BIGINT UNSIGNED NULL,
  related_order_id BIGINT UNSIGNED NULL,
  last_message_at DATETIME(3) NULL,
  last_agent_reply_at DATETIME(3) NULL,
  ended_at DATETIME(3) NULL,
  evaluation_status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  evaluation_due_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_kefu_session_1 (conversation_id),
  KEY idx_kefu_session_user_id (user_id),
  KEY idx_kefu_session_agent_id (agent_id),
  KEY idx_kefu_session_related_order_id (related_order_id),
  CONSTRAINT fk_kefu_session_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id),
  CONSTRAINT fk_kefu_session_agent_id FOREIGN KEY (agent_id) REFERENCES mall_kefu_agent (id),
  CONSTRAINT fk_kefu_session_related_order_id FOREIGN KEY (related_order_id) REFERENCES mall_order (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_kefu_message (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  message_no VARCHAR(64) NOT NULL,
  session_id BIGINT UNSIGNED NOT NULL,
  sender_type VARCHAR(20) NOT NULL,
  sender_id BIGINT UNSIGNED NULL,
  content_type VARCHAR(20) NOT NULL DEFAULT 'TEXT',
  content_json JSON NOT NULL,
  reply_to_id BIGINT UNSIGNED NULL,
  is_read TINYINT(1) NOT NULL DEFAULT 0,
  read_at DATETIME(3) NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_kefu_message_1 (message_no),
  KEY idx_kefu_message_session_id (session_id),
  KEY idx_kefu_message_reply_to_id (reply_to_id),
  CONSTRAINT fk_kefu_message_session_id FOREIGN KEY (session_id) REFERENCES mall_kefu_session (id),
  CONSTRAINT fk_kefu_message_reply_to_id FOREIGN KEY (reply_to_id) REFERENCES mall_kefu_message (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_kefu_message_attachment (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  message_id BIGINT UNSIGNED NOT NULL,
  file_id BIGINT UNSIGNED NULL,
  url VARCHAR(1000) NULL,
  mime_type VARCHAR(128) NULL,
  width INT NULL,
  height INT NULL,
  duration INT NULL,
  sort INT NOT NULL DEFAULT 0,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  KEY idx_kefu_message_attachment_message_id (message_id),
  KEY idx_kefu_message_attachment_file_id (file_id),
  CONSTRAINT fk_kefu_message_attachment_message_id FOREIGN KEY (message_id) REFERENCES mall_kefu_message (id),
  CONSTRAINT fk_kefu_message_attachment_file_id FOREIGN KEY (file_id) REFERENCES mall_file (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_kefu_session_order (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  session_id BIGINT UNSIGNED NOT NULL,
  order_id BIGINT UNSIGNED NOT NULL,
  source VARCHAR(32) NULL,
  is_primary TINYINT(1) NOT NULL DEFAULT 0,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_kefu_session_order_1 (session_id,order_id),
  KEY idx_kefu_session_order_session_id (session_id),
  KEY idx_kefu_session_order_order_id (order_id),
  CONSTRAINT fk_kefu_session_order_session_id FOREIGN KEY (session_id) REFERENCES mall_kefu_session (id),
  CONSTRAINT fk_kefu_session_order_order_id FOREIGN KEY (order_id) REFERENCES mall_order (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_kefu_transfer (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  session_id BIGINT UNSIGNED NOT NULL,
  from_mode VARCHAR(20) NULL,
  to_mode VARCHAR(20) NOT NULL,
  reason VARCHAR(500) NULL,
  queue_position INT NULL,
  agent_id BIGINT UNSIGNED NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  requested_at DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  assigned_at DATETIME(3) NULL,
  finished_at DATETIME(3) NULL,
  PRIMARY KEY (id),
  KEY idx_kefu_transfer_session_id (session_id),
  KEY idx_kefu_transfer_agent_id (agent_id),
  CONSTRAINT fk_kefu_transfer_session_id FOREIGN KEY (session_id) REFERENCES mall_kefu_session (id),
  CONSTRAINT fk_kefu_transfer_agent_id FOREIGN KEY (agent_id) REFERENCES mall_kefu_agent (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_kefu_evaluation (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  session_id BIGINT UNSIGNED NOT NULL,
  conversation_id VARCHAR(64) NOT NULL,
  user_id BIGINT UNSIGNED NOT NULL,
  order_id BIGINT UNSIGNED NULL,
  agent_type VARCHAR(20) NULL,
  trigger_type VARCHAR(20) NOT NULL,
  rating TINYINT NOT NULL,
  tags_json JSON NULL,
  content VARCHAR(500) NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_kefu_evaluation_1 (session_id),
  UNIQUE KEY uk_kefu_evaluation_2 (conversation_id),
  KEY idx_kefu_evaluation_session_id (session_id),
  KEY idx_kefu_evaluation_user_id (user_id),
  KEY idx_kefu_evaluation_order_id (order_id),
  CONSTRAINT fk_kefu_evaluation_session_id FOREIGN KEY (session_id) REFERENCES mall_kefu_session (id),
  CONSTRAINT fk_kefu_evaluation_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id),
  CONSTRAINT fk_kefu_evaluation_order_id FOREIGN KEY (order_id) REFERENCES mall_order (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_coupon_template (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  name VARCHAR(100) NOT NULL,
  title VARCHAR(255) NULL,
  coupon_type VARCHAR(20) NOT NULL,
  discount_amount DECIMAL(18,2) NULL,
  discount_rate DECIMAL(10,4) NULL,
  min_order_amount DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  total_count INT NOT NULL DEFAULT 0,
  received_count INT NOT NULL DEFAULT 0,
  per_user_limit INT NOT NULL DEFAULT 1,
  product_scope VARCHAR(32) NOT NULL DEFAULT 'ALL',
  scope_ids_json JSON NULL,
  valid_type VARCHAR(20) NOT NULL DEFAULT 'FIXED',
  valid_start_at DATETIME(3) NULL,
  valid_end_at DATETIME(3) NULL,
  valid_days INT NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'DRAFT',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_user_coupon (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  user_id BIGINT UNSIGNED NOT NULL,
  template_id BIGINT UNSIGNED NOT NULL,
  coupon_code VARCHAR(64) NOT NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'UNUSED',
  received_at DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  valid_start_at DATETIME(3) NULL,
  valid_end_at DATETIME(3) NULL,
  used_at DATETIME(3) NULL,
  used_order_id BIGINT UNSIGNED NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_user_coupon_1 (coupon_code),
  KEY idx_user_coupon_user_id (user_id),
  KEY idx_user_coupon_template_id (template_id),
  KEY idx_user_coupon_used_order_id (used_order_id),
  CONSTRAINT fk_user_coupon_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id),
  CONSTRAINT fk_user_coupon_template_id FOREIGN KEY (template_id) REFERENCES mall_coupon_template (id),
  CONSTRAINT fk_user_coupon_used_order_id FOREIGN KEY (used_order_id) REFERENCES mall_order (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_order_coupon (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  order_id BIGINT UNSIGNED NOT NULL,
  user_coupon_id BIGINT UNSIGNED NULL,
  template_id BIGINT UNSIGNED NULL,
  coupon_name VARCHAR(255) NULL,
  discount_amount DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  snapshot_json JSON NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  KEY idx_order_coupon_order_id (order_id),
  KEY idx_order_coupon_user_coupon_id (user_coupon_id),
  KEY idx_order_coupon_template_id (template_id),
  CONSTRAINT fk_order_coupon_order_id FOREIGN KEY (order_id) REFERENCES mall_order (id),
  CONSTRAINT fk_order_coupon_user_coupon_id FOREIGN KEY (user_coupon_id) REFERENCES mall_user_coupon (id),
  CONSTRAINT fk_order_coupon_template_id FOREIGN KEY (template_id) REFERENCES mall_coupon_template (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_cart_item (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  user_id BIGINT UNSIGNED NOT NULL,
  sku_id BIGINT UNSIGNED NOT NULL,
  count INT NOT NULL DEFAULT 1,
  selected TINYINT(1) NOT NULL DEFAULT 1,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  last_selected_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_cart_item_1 (user_id,sku_id),
  KEY idx_cart_item_user_id (user_id),
  KEY idx_cart_item_sku_id (sku_id),
  CONSTRAINT fk_cart_item_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id),
  CONSTRAINT fk_cart_item_sku_id FOREIGN KEY (sku_id) REFERENCES mall_product_sku (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_product_comment (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  user_id BIGINT UNSIGNED NOT NULL,
  order_item_id BIGINT UNSIGNED NOT NULL,
  spu_id BIGINT UNSIGNED NOT NULL,
  sku_id BIGINT UNSIGNED NULL,
  rating TINYINT NOT NULL,
  content VARCHAR(2000) NULL,
  is_anonymous TINYINT(1) NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  reply_content VARCHAR(2000) NULL,
  replied_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_product_comment_1 (order_item_id),
  KEY idx_product_comment_user_id (user_id),
  KEY idx_product_comment_order_item_id (order_item_id),
  KEY idx_product_comment_spu_id (spu_id),
  KEY idx_product_comment_sku_id (sku_id),
  CONSTRAINT fk_product_comment_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id),
  CONSTRAINT fk_product_comment_order_item_id FOREIGN KEY (order_item_id) REFERENCES mall_order_item (id),
  CONSTRAINT fk_product_comment_spu_id FOREIGN KEY (spu_id) REFERENCES mall_product_spu (id),
  CONSTRAINT fk_product_comment_sku_id FOREIGN KEY (sku_id) REFERENCES mall_product_sku (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_product_comment_image (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  comment_id BIGINT UNSIGNED NOT NULL,
  file_id BIGINT UNSIGNED NULL,
  image_url VARCHAR(1000) NULL,
  sort INT NOT NULL DEFAULT 0,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  KEY idx_product_comment_image_comment_id (comment_id),
  KEY idx_product_comment_image_file_id (file_id),
  CONSTRAINT fk_product_comment_image_comment_id FOREIGN KEY (comment_id) REFERENCES mall_product_comment (id),
  CONSTRAINT fk_product_comment_image_file_id FOREIGN KEY (file_id) REFERENCES mall_file (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_product_favorite (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  user_id BIGINT UNSIGNED NOT NULL,
  spu_id BIGINT UNSIGNED NOT NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_product_favorite_1 (user_id,spu_id),
  KEY idx_product_favorite_user_id (user_id),
  KEY idx_product_favorite_spu_id (spu_id),
  CONSTRAINT fk_product_favorite_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id),
  CONSTRAINT fk_product_favorite_spu_id FOREIGN KEY (spu_id) REFERENCES mall_product_spu (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_product_browse_history (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  user_id BIGINT UNSIGNED NOT NULL,
  spu_id BIGINT UNSIGNED NOT NULL,
  last_view_at DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  view_count INT NOT NULL DEFAULT 1,
  PRIMARY KEY (id),
  UNIQUE KEY uk_product_browse_history_1 (user_id,spu_id),
  KEY idx_product_browse_history_user_id (user_id),
  KEY idx_product_browse_history_spu_id (spu_id),
  CONSTRAINT fk_product_browse_history_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id),
  CONSTRAINT fk_product_browse_history_spu_id FOREIGN KEY (spu_id) REFERENCES mall_product_spu (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_product_search_history (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  user_id BIGINT UNSIGNED NOT NULL,
  keyword VARCHAR(255) NOT NULL,
  search_count INT NOT NULL DEFAULT 1,
  last_search_at DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_product_search_history_1 (user_id,keyword),
  KEY idx_product_search_history_user_id (user_id),
  CONSTRAINT fk_product_search_history_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_home_page (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  page_code VARCHAR(64) NOT NULL,
  page_name VARCHAR(100) NOT NULL,
  platform VARCHAR(32) NOT NULL DEFAULT 'mini_program',
  status VARCHAR(20) NOT NULL DEFAULT 'DRAFT',
  version INT NOT NULL DEFAULT 1,
  published_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_home_page_1 (page_code,version)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_home_component (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  page_id BIGINT UNSIGNED NOT NULL,
  component_type VARCHAR(32) NOT NULL,
  title VARCHAR(255) NULL,
  config_json JSON NULL,
  sort INT NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  start_at DATETIME(3) NULL,
  end_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_home_component_page_id (page_id),
  CONSTRAINT fk_home_component_page_id FOREIGN KEY (page_id) REFERENCES mall_home_page (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_home_component_item (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  component_id BIGINT UNSIGNED NOT NULL,
  ref_type VARCHAR(32) NOT NULL,
  ref_id BIGINT UNSIGNED NULL,
  title VARCHAR(255) NULL,
  image_url VARCHAR(1000) NULL,
  link_url VARCHAR(1000) NULL,
  sort INT NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_home_component_item_component_id (component_id),
  CONSTRAINT fk_home_component_item_component_id FOREIGN KEY (component_id) REFERENCES mall_home_component (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_article (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  title VARCHAR(255) NOT NULL,
  cover_url VARCHAR(1000) NULL,
  summary VARCHAR(500) NULL,
  content MEDIUMTEXT NULL,
  category_code VARCHAR(64) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'DRAFT',
  published_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_faq (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  question VARCHAR(500) NOT NULL,
  answer MEDIUMTEXT NOT NULL,
  category_code VARCHAR(64) NULL,
  sort INT NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_trade_config (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  config_key VARCHAR(128) NOT NULL,
  config_value VARCHAR(2000) NULL,
  value_type VARCHAR(20) NOT NULL DEFAULT 'STRING',
  description VARCHAR(500) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_trade_config_1 (config_key)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_seckill_config (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  name VARCHAR(100) NOT NULL,
  start_at DATETIME(3) NOT NULL,
  end_at DATETIME(3) NOT NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'DRAFT',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_seckill_activity (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  config_id BIGINT UNSIGNED NOT NULL,
  name VARCHAR(100) NOT NULL,
  limit_rule_json JSON NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'DRAFT',
  start_at DATETIME(3) NULL,
  end_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_seckill_activity_config_id (config_id),
  CONSTRAINT fk_seckill_activity_config_id FOREIGN KEY (config_id) REFERENCES mall_seckill_config (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_seckill_item (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  activity_id BIGINT UNSIGNED NOT NULL,
  spu_id BIGINT UNSIGNED NOT NULL,
  sku_id BIGINT UNSIGNED NOT NULL,
  seckill_price DECIMAL(18,2) NOT NULL,
  stock INT NOT NULL DEFAULT 0,
  limit_count INT NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_seckill_item_1 (activity_id,sku_id),
  KEY idx_seckill_item_activity_id (activity_id),
  KEY idx_seckill_item_spu_id (spu_id),
  KEY idx_seckill_item_sku_id (sku_id),
  CONSTRAINT fk_seckill_item_activity_id FOREIGN KEY (activity_id) REFERENCES mall_seckill_activity (id),
  CONSTRAINT fk_seckill_item_spu_id FOREIGN KEY (spu_id) REFERENCES mall_product_spu (id),
  CONSTRAINT fk_seckill_item_sku_id FOREIGN KEY (sku_id) REFERENCES mall_product_sku (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_combination_activity (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  name VARCHAR(100) NOT NULL,
  spu_id BIGINT UNSIGNED NOT NULL,
  group_price DECIMAL(18,2) NOT NULL,
  member_count INT NOT NULL,
  valid_start_at DATETIME(3) NULL,
  valid_end_at DATETIME(3) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'DRAFT',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_combination_activity_spu_id (spu_id),
  CONSTRAINT fk_combination_activity_spu_id FOREIGN KEY (spu_id) REFERENCES mall_product_spu (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_combination_record (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  activity_id BIGINT UNSIGNED NOT NULL,
  leader_user_id BIGINT UNSIGNED NOT NULL,
  order_id BIGINT UNSIGNED NULL,
  current_count INT NOT NULL DEFAULT 1,
  status VARCHAR(20) NOT NULL DEFAULT 'IN_PROGRESS',
  expire_at DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_combination_record_activity_id (activity_id),
  KEY idx_combination_record_leader_user_id (leader_user_id),
  KEY idx_combination_record_order_id (order_id),
  CONSTRAINT fk_combination_record_activity_id FOREIGN KEY (activity_id) REFERENCES mall_combination_activity (id),
  CONSTRAINT fk_combination_record_leader_user_id FOREIGN KEY (leader_user_id) REFERENCES mall_user (id),
  CONSTRAINT fk_combination_record_order_id FOREIGN KEY (order_id) REFERENCES mall_order (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_point_activity (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  spu_id BIGINT UNSIGNED NOT NULL,
  sku_id BIGINT UNSIGNED NOT NULL,
  point_price INT NOT NULL,
  cash_balance_amount DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  stock INT NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'DRAFT',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_point_activity_spu_id (spu_id),
  KEY idx_point_activity_sku_id (sku_id),
  CONSTRAINT fk_point_activity_spu_id FOREIGN KEY (spu_id) REFERENCES mall_product_spu (id),
  CONSTRAINT fk_point_activity_sku_id FOREIGN KEY (sku_id) REFERENCES mall_product_sku (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_reward_activity (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  name VARCHAR(100) NOT NULL,
  rule_json JSON NOT NULL,
  scope_json JSON NULL,
  valid_start_at DATETIME(3) NULL,
  valid_end_at DATETIME(3) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'DRAFT',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_brokerage_user (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  user_id BIGINT UNSIGNED NOT NULL,
  referral_code VARCHAR(64) NOT NULL,
  total_commission DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  withdrawable_commission DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  frozen_commission DECIMAL(18,2) NOT NULL DEFAULT 0.00,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_brokerage_user_1 (user_id),
  UNIQUE KEY uk_brokerage_user_2 (referral_code),
  KEY idx_brokerage_user_user_id (user_id),
  CONSTRAINT fk_brokerage_user_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_brokerage_relation (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  user_id BIGINT UNSIGNED NOT NULL,
  child_user_id BIGINT UNSIGNED NOT NULL,
  level INT NOT NULL DEFAULT 1,
  bound_at DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_brokerage_relation_1 (user_id,child_user_id),
  KEY idx_brokerage_relation_user_id (user_id),
  KEY idx_brokerage_relation_child_user_id (child_user_id),
  CONSTRAINT fk_brokerage_relation_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id),
  CONSTRAINT fk_brokerage_relation_child_user_id FOREIGN KEY (child_user_id) REFERENCES mall_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_brokerage_record (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  order_id BIGINT UNSIGNED NULL,
  order_item_id BIGINT UNSIGNED NULL,
  brokerage_user_id BIGINT UNSIGNED NOT NULL,
  commission_amount DECIMAL(18,2) NOT NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'FROZEN',
  settled_at DATETIME(3) NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_brokerage_record_1 (order_id,order_item_id,brokerage_user_id),
  KEY idx_brokerage_record_order_id (order_id),
  KEY idx_brokerage_record_order_item_id (order_item_id),
  KEY idx_brokerage_record_brokerage_user_id (brokerage_user_id),
  CONSTRAINT fk_brokerage_record_order_id FOREIGN KEY (order_id) REFERENCES mall_order (id),
  CONSTRAINT fk_brokerage_record_order_item_id FOREIGN KEY (order_item_id) REFERENCES mall_order_item (id),
  CONSTRAINT fk_brokerage_record_brokerage_user_id FOREIGN KEY (brokerage_user_id) REFERENCES mall_brokerage_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_brokerage_withdraw (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  brokerage_user_id BIGINT UNSIGNED NOT NULL,
  withdraw_no VARCHAR(64) NOT NULL,
  amount DECIMAL(18,2) NOT NULL,
  account_type VARCHAR(32) NOT NULL,
  audit_status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  payout_status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  remark VARCHAR(500) NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_brokerage_withdraw_1 (withdraw_no),
  KEY idx_brokerage_withdraw_brokerage_user_id (brokerage_user_id),
  CONSTRAINT fk_brokerage_withdraw_brokerage_user_id FOREIGN KEY (brokerage_user_id) REFERENCES mall_brokerage_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_signin_config (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  day_no INT NOT NULL,
  points INT NOT NULL,
  continuous_bonus INT NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_signin_config_1 (day_no)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_signin_record (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  user_id BIGINT UNSIGNED NOT NULL,
  signin_date DATE NOT NULL,
  points INT NOT NULL,
  continuous_days INT NOT NULL DEFAULT 1,
  created_at DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_signin_record_1 (user_id,signin_date),
  KEY idx_signin_record_user_id (user_id),
  CONSTRAINT fk_signin_record_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_support_ticket (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  ticket_no VARCHAR(64) NOT NULL,
  user_id BIGINT UNSIGNED NULL,
  source_channel VARCHAR(32) NOT NULL,
  source_ref VARCHAR(128) NULL,
  session_id BIGINT UNSIGNED NULL,
  order_id BIGINT UNSIGNED NULL,
  title VARCHAR(255) NOT NULL,
  description TEXT NULL,
  category_code VARCHAR(64) NULL,
  priority VARCHAR(20) NOT NULL DEFAULT 'MEDIUM',
  status VARCHAR(32) NOT NULL DEFAULT 'PENDING',
  group_id BIGINT UNSIGNED NULL,
  assignee_agent_id BIGINT UNSIGNED NULL,
  created_by_type VARCHAR(20) NOT NULL DEFAULT 'USER',
  created_by_id BIGINT UNSIGNED NULL,
  first_response_due_at DATETIME(3) NULL,
  resolution_due_at DATETIME(3) NULL,
  first_responded_at DATETIME(3) NULL,
  resolved_at DATETIME(3) NULL,
  closed_at DATETIME(3) NULL,
  last_activity_at DATETIME(3) NULL,
  version INT NOT NULL DEFAULT 0,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_support_ticket_1 (ticket_no),
  KEY idx_support_ticket_user_id (user_id),
  KEY idx_support_ticket_session_id (session_id),
  KEY idx_support_ticket_order_id (order_id),
  KEY idx_support_ticket_group_id (group_id),
  KEY idx_support_ticket_assignee_agent_id (assignee_agent_id),
  CONSTRAINT fk_support_ticket_user_id FOREIGN KEY (user_id) REFERENCES mall_user (id),
  CONSTRAINT fk_support_ticket_session_id FOREIGN KEY (session_id) REFERENCES mall_kefu_session (id),
  CONSTRAINT fk_support_ticket_order_id FOREIGN KEY (order_id) REFERENCES mall_order (id),
  CONSTRAINT fk_support_ticket_group_id FOREIGN KEY (group_id) REFERENCES mall_kefu_group (id),
  CONSTRAINT fk_support_ticket_assignee_agent_id FOREIGN KEY (assignee_agent_id) REFERENCES mall_kefu_agent (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_support_ticket_log (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  ticket_id BIGINT UNSIGNED NOT NULL,
  event_type VARCHAR(32) NOT NULL,
  from_value VARCHAR(255) NULL,
  to_value VARCHAR(255) NULL,
  operator_type VARCHAR(32) NOT NULL,
  operator_id BIGINT UNSIGNED NULL,
  remark VARCHAR(500) NULL,
  extra_json JSON NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  KEY idx_support_ticket_log_ticket_id (ticket_id),
  CONSTRAINT fk_support_ticket_log_ticket_id FOREIGN KEY (ticket_id) REFERENCES mall_support_ticket (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_support_ticket_tag_dict (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  tag_code VARCHAR(64) NOT NULL,
  tag_name VARCHAR(100) NOT NULL,
  color VARCHAR(32) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_support_ticket_tag_dict_1 (tag_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_support_ticket_tag (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  ticket_id BIGINT UNSIGNED NOT NULL,
  tag_id BIGINT UNSIGNED NOT NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_support_ticket_tag_1 (ticket_id,tag_id),
  KEY idx_support_ticket_tag_ticket_id (ticket_id),
  KEY idx_support_ticket_tag_tag_id (tag_id),
  CONSTRAINT fk_support_ticket_tag_ticket_id FOREIGN KEY (ticket_id) REFERENCES mall_support_ticket (id),
  CONSTRAINT fk_support_ticket_tag_tag_id FOREIGN KEY (tag_id) REFERENCES mall_support_ticket_tag_dict (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_support_ticket_tag_rel (
  ticket_id BIGINT UNSIGNED NOT NULL,
  tag_id BIGINT UNSIGNED NOT NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (ticket_id,tag_id),
  KEY idx_support_ticket_tag_rel_ticket_id (ticket_id),
  KEY idx_support_ticket_tag_rel_tag_id (tag_id),
  CONSTRAINT fk_support_ticket_tag_rel_ticket_id FOREIGN KEY (ticket_id) REFERENCES mall_support_ticket (id),
  CONSTRAINT fk_support_ticket_tag_rel_tag_id FOREIGN KEY (tag_id) REFERENCES mall_support_ticket_tag_dict (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_sla_calendar (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  calendar_name VARCHAR(100) NOT NULL,
  timezone VARCHAR(64) NOT NULL DEFAULT 'Asia/Shanghai',
  weekly_schedule_json JSON NULL,
  holiday_policy VARCHAR(32) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_sla_policy (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  policy_name VARCHAR(100) NOT NULL,
  priority VARCHAR(20) NOT NULL,
  first_response_minutes INT NOT NULL,
  resolution_minutes INT NOT NULL,
  warning_before_minutes INT NOT NULL DEFAULT 0,
  business_hours_only TINYINT(1) NOT NULL DEFAULT 0,
  calendar_id BIGINT UNSIGNED NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  effective_from DATETIME(3) NOT NULL,
  effective_to DATETIME(3) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_sla_policy_1 (priority,effective_from),
  KEY idx_sla_policy_calendar_id (calendar_id),
  CONSTRAINT fk_sla_policy_calendar_id FOREIGN KEY (calendar_id) REFERENCES mall_sla_calendar (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_system_config (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  config_group VARCHAR(64) NOT NULL,
  config_key VARCHAR(128) NOT NULL,
  config_value TEXT NULL,
  value_type VARCHAR(20) NOT NULL DEFAULT 'STRING',
  is_secret TINYINT(1) NOT NULL DEFAULT 0,
  description VARCHAR(500) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_system_config_1 (config_group,config_key)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_notification_rule (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  event_code VARCHAR(64) NOT NULL,
  channel VARCHAR(32) NOT NULL,
  enabled TINYINT(1) NOT NULL DEFAULT 1,
  recipient_scope VARCHAR(64) NOT NULL,
  config_json JSON NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_notification_rule_1 (event_code,channel,recipient_scope)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_ai_config (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  provider VARCHAR(64) NOT NULL,
  model_name VARCHAR(128) NOT NULL,
  credential_ciphertext VARBINARY(4096) NULL,
  confidence_threshold DECIMAL(10,4) NULL,
  auto_reply_enabled TINYINT(1) NOT NULL DEFAULT 0,
  suggestion_enabled TINYINT(1) NOT NULL DEFAULT 1,
  sentiment_enabled TINYINT(1) NOT NULL DEFAULT 0,
  status VARCHAR(20) NOT NULL DEFAULT 'DISABLED',
  config_json JSON NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_knowledge_document (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  name VARCHAR(255) NOT NULL,
  file_id BIGINT UNSIGNED NULL,
  file_type VARCHAR(64) NULL,
  sync_status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  source_type VARCHAR(32) NOT NULL,
  source_ref VARCHAR(1000) NULL,
  chunk_count INT NOT NULL DEFAULT 0,
  vector_collection VARCHAR(255) NULL,
  external_ref VARCHAR(1000) NULL,
  last_synced_at DATETIME(3) NULL,
  error_message VARCHAR(2000) NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_knowledge_document_file_id (file_id),
  CONSTRAINT fk_knowledge_document_file_id FOREIGN KEY (file_id) REFERENCES mall_file (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_integration (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  integration_code VARCHAR(64) NOT NULL,
  integration_name VARCHAR(100) NOT NULL,
  provider VARCHAR(64) NOT NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'DISCONNECTED',
  connected_at DATETIME(3) NULL,
  last_sync_at DATETIME(3) NULL,
  credential_ciphertext VARBINARY(4096) NULL,
  config_json JSON NULL,
  last_error VARCHAR(2000) NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  UNIQUE KEY uk_integration_1 (integration_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_webhook_endpoint (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  name VARCHAR(100) NOT NULL,
  endpoint_url VARCHAR(1000) NOT NULL,
  secret_ciphertext VARBINARY(2048) NULL,
  enabled TINYINT(1) NOT NULL DEFAULT 1,
  timeout_ms INT NOT NULL DEFAULT 5000,
  retry_policy_json JSON NULL,
  creator BIGINT UNSIGNED NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  updater BIGINT UNSIGNED NULL,
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  deleted TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_webhook_subscription (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  endpoint_id BIGINT UNSIGNED NOT NULL,
  event_code VARCHAR(64) NOT NULL,
  enabled TINYINT(1) NOT NULL DEFAULT 1,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_webhook_subscription_1 (endpoint_id,event_code),
  KEY idx_webhook_subscription_endpoint_id (endpoint_id),
  CONSTRAINT fk_webhook_subscription_endpoint_id FOREIGN KEY (endpoint_id) REFERENCES mall_webhook_endpoint (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_webhook_delivery (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  endpoint_id BIGINT UNSIGNED NOT NULL,
  event_id VARCHAR(128) NOT NULL,
  event_code VARCHAR(64) NOT NULL,
  request_summary JSON NULL,
  response_status INT NULL,
  attempt_count INT NOT NULL DEFAULT 0,
  next_retry_at DATETIME(3) NULL,
  delivery_status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
  last_error VARCHAR(2000) NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  update_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_webhook_delivery_1 (endpoint_id,event_id),
  KEY idx_webhook_delivery_endpoint_id (endpoint_id),
  CONSTRAINT fk_webhook_delivery_endpoint_id FOREIGN KEY (endpoint_id) REFERENCES mall_webhook_endpoint (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_operation_log (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  operator_admin_user_id BIGINT UNSIGNED NULL,
  client_type VARCHAR(20) NOT NULL DEFAULT 'admin',
  module VARCHAR(64) NOT NULL,
  action VARCHAR(64) NOT NULL,
  target_type VARCHAR(64) NULL,
  target_id BIGINT UNSIGNED NULL,
  change_summary JSON NULL,
  result VARCHAR(20) NOT NULL DEFAULT 'SUCCESS',
  ip VARCHAR(64) NULL,
  user_agent VARCHAR(1000) NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  KEY idx_operation_log_operator_admin_user_id (operator_admin_user_id),
  CONSTRAINT fk_operation_log_operator_admin_user_id FOREIGN KEY (operator_admin_user_id) REFERENCES mall_admin_user (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS mall_idempotency_record (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  idempotency_key VARCHAR(128) NOT NULL,
  biz_type VARCHAR(64) NOT NULL,
  biz_id BIGINT UNSIGNED NULL,
  request_summary JSON NULL,
  execution_result JSON NULL,
  expires_at DATETIME(3) NULL,
  create_time DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (id),
  UNIQUE KEY uk_idempotency_record_1 (idempotency_key)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET FOREIGN_KEY_CHECKS=1;

INSERT IGNORE INTO mall_admin_role (role_code,role_name,description,status) VALUES ('SUPER_ADMIN','超级管理员','全量管理端权限','ACTIVE'),('SUPPORT_AGENT','客服坐席','客服会话和工单处理权限','ACTIVE'),('OPERATIONS','运营人员','商品、订单和内容运营权限','ACTIVE');

INSERT IGNORE INTO mall_admin_permission (permission_code,permission_name,permission_type,resource_key,status,sort) VALUES ('dashboard:view','工作台','MENU','dashboard','ACTIVE',10),('ticket:read','查看工单','API','support.ticket.read','ACTIVE',20),('ticket:write','处理工单','API','support.ticket.write','ACTIVE',30),('ticket:assign','分配工单','API','support.ticket.assign','ACTIVE',40),('order:read','查看订单','API','order.read','ACTIVE',50),('order:write','操作订单','API','order.write','ACTIVE',60),('product:write','管理商品','API','product.write','ACTIVE',70),('permission:write','管理权限','API','permission.write','ACTIVE',80),('config:write','管理配置','API','config.write','ACTIVE',90),('audit:read','查看审计日志','API','audit.read','ACTIVE',100);

INSERT IGNORE INTO mall_kefu_group (group_code,group_name,description,status,sort) VALUES ('GROUP_1','一组','默认客服组','ACTIVE',10),('GROUP_2','二组','默认客服组','ACTIVE',20);

INSERT IGNORE INTO mall_sla_policy (policy_name,priority,first_response_minutes,resolution_minutes,warning_before_minutes,business_hours_only,status,effective_from) VALUES ('低优先级默认 SLA','LOW',120,1440,60,0,'ACTIVE','2026-01-01 00:00:00.000'),('中优先级默认 SLA','MEDIUM',60,480,30,0,'ACTIVE','2026-01-01 00:00:00.000'),('高优先级默认 SLA','HIGH',30,120,15,0,'ACTIVE','2026-01-01 00:00:00.000'),('紧急默认 SLA','URGENT',10,60,5,0,'ACTIVE','2026-01-01 00:00:00.000');

INSERT IGNORE INTO mall_system_config (config_group,config_key,config_value,value_type,is_secret,description) VALUES ('system','timezone','Asia/Shanghai','STRING',0,'统一业务时区'),('system','work_start','09:00','STRING',0,'默认工作开始时间'),('system','work_end','18:00','STRING',0,'默认工作结束时间'),('support','default_ticket_priority','MEDIUM','STRING',0,'新工单默认优先级'),('support','default_ticket_channel','wechat_mini_program','STRING',0,'新工单默认来源渠道');

INSERT IGNORE INTO mall_notification_rule (event_code,channel,enabled,recipient_scope,config_json) VALUES ('TICKET_CREATED','IN_APP',1,'ASSIGNEE','{}'),('TICKET_SLA_OVERDUE','IN_APP',1,'GROUP_LEADER','{}'),('NEW_SESSION','IN_APP',1,'ONLINE_AGENTS','{}');

INSERT IGNORE INTO mall_trade_config (config_key,config_value,value_type,description) VALUES ('payment_expire_minutes','60','INT','待支付订单默认过期分钟数'),('allow_after_sale_days','7','INT','默认售后申请天数');

INSERT IGNORE INTO mall_user_level (name,level_no,growth_min,growth_max,status,sort) VALUES ('普通会员',1,0,999,'ACTIVE',10),('高级会员',2,1000,4999,'ACTIVE',20),('VIP会员',3,5000,NULL,'ACTIVE',30);

INSERT IGNORE INTO mall_admin_user (username,password_hash,display_name,status,password_changed_at) VALUES ('admin','scrypt$N=16384$r=8$p=1$4AnnLXsx0CWi5G7YoxFkHg$_tWfLVD25TAAsrYkCwrUzUc4geoVaGrSYqdez9vuNzvhv8BC6ZwcithY5TQYHWN-lIPTAP1qnj0fgxL89nVSqQ','系统管理员','ACTIVE',CURRENT_TIMESTAMP(3));

INSERT IGNORE INTO mall_admin_user_role (admin_user_id,role_id) SELECT u.id,r.id FROM mall_admin_user u JOIN mall_admin_role r ON r.role_code='SUPER_ADMIN' WHERE u.username='admin';

INSERT IGNORE INTO mall_admin_role_permission (role_id,permission_id) SELECT r.id,p.id FROM mall_admin_role r CROSS JOIN mall_admin_permission p WHERE r.role_code='SUPER_ADMIN';

INSERT IGNORE INTO mall_kefu_agent (admin_user_id,display_name,agent_type,presence_status,max_session_count,sort,status) SELECT id,'系统管理员','HUMAN','OFFLINE',10,0,'ACTIVE' FROM mall_admin_user WHERE username='admin';

INSERT IGNORE INTO mall_kefu_agent_group (agent_id,group_id,is_primary) SELECT a.id,g.id,1 FROM mall_kefu_agent a JOIN mall_admin_user u ON u.id=a.admin_user_id JOIN mall_kefu_group g ON g.group_code='GROUP_1' WHERE u.username='admin';

SELECT COUNT(*) AS unified_table_count FROM information_schema.tables WHERE table_schema=DATABASE() AND table_name LIKE 'mall_%';
