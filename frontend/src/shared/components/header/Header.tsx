import { Container, Dropdown } from "react-bootstrap";
import { Form, Link } from "react-router";
import {
	FiSearch,
	FiShoppingCart,
	FiBell,
	FiHelpCircle,
	FiShoppingBag,
} from "react-icons/fi";

import { useAuth } from "../../../features/auth/context/AuthContext";

const searchKeywords = [
	"Áo thun",
	"Áo sơ mi",
	"Áo khoác",
	"Quần jean",
	"Váy",
	"Giày",
	"Túi xách",
	"Phụ kiện",
];

export const Header = () => {
	const { user, isAuthenticated, logoutUser } = useAuth();

	const isSeller = user?.roles?.includes("Seller");
	const isAdmin = user?.roles?.includes("Admin");

	return (
		<header className="header">
			<Container>
				{/* Thanh điều hướng trên cùng */}
				<nav className="header__navbar">
					<div className="header__navbar-list">
						{isAdmin && <Link to="/admin">Kênh quản trị</Link>}

						{isSeller ? (
							<Link to="/seller">Kênh người bán</Link>
						) : !isAuthenticated || user?.roles?.includes("Customer") ? (
							<Link to="/shops/apply">Trở thành người bán</Link>
						) : null}

						<Link to="/">Trang chủ</Link>

						<Link to="/products">Khám phá thời trang</Link>
					</div>

					<div className="header__navbar-list">
						{/* Thông báo */}
						<Dropdown align="end">
							<Dropdown.Toggle variant="link" className="header__nav-button">
								<FiBell size={15} />
								Thông báo
							</Dropdown.Toggle>

							<Dropdown.Menu>
								<Dropdown.Header> Thông báo</Dropdown.Header>

								<Dropdown.ItemText className="text-secondary small">
									Chưa tích hợp thông báo tự động.
								</Dropdown.ItemText>

								<Dropdown.Divider />

								<Dropdown.Item as={Link} to="/orders">
									Theo dõi đơn hàng
								</Dropdown.Item>
							</Dropdown.Menu>
						</Dropdown>

						{/* Hỗ trợ */}
						<Dropdown align="end">
							<Dropdown.Toggle variant="link" className="header__nav-button">
								<FiHelpCircle size={15} /> Hỗ trợ
							</Dropdown.Toggle>

							<Dropdown.Menu>
								<Dropdown.Header>Hỗ trợ khách hàng</Dropdown.Header>

								<Dropdown.Item as={Link} to="/orders">
									Kiểm tra đơn hàng
								</Dropdown.Item>

								<Dropdown.Item as={Link} to="/account/addresses">
									Địa chỉ giao hàng
								</Dropdown.Item>

								<Dropdown.Item as={Link} to="/account/try-on-history">
									Lịch sử thử đồ AI
								</Dropdown.Item>
							</Dropdown.Menu>
						</Dropdown>

						{isAuthenticated ? (
							<Dropdown align="end">
								<Dropdown.Toggle variant="link" className="header__nav-button">
									{user?.fullName || user?.userName}
								</Dropdown.Toggle>

								<Dropdown.Menu>
									<Dropdown.Item as={Link} to="/account/profile">
										Tài khoản của tôi
									</Dropdown.Item>

									<Dropdown.Item as={Link} to="/orders">
										Đơn mua
									</Dropdown.Item>

									<Dropdown.Divider />

									<Dropdown.Item onClick={logoutUser}>Đăng xuất</Dropdown.Item>
								</Dropdown.Menu>
							</Dropdown>
						) : (
							<>
								<Link to="/register">Đăng ký</Link>
								<Link to="/login">Đăng nhập</Link>
							</>
						)}
					</div>
				</nav>

				{/* Logo, tìm kiếm và giỏ hàng */}
				<div className="header-with-search">
					<div className="header__logo">
						<Link to="/" className="header__logo-link">
							<FiShoppingBag size={36} />
							FASHION AI
						</Link>
					</div>

					<div className="header__search-area">
						<Form method="get" action="/products" className="header__search">
							<input
								type="search"
								name="search"
								className="header__search-input"
								placeholder="Tìm kiếm sản phẩm thời trang..."
								aria-label="Tìm kiếm sản phẩm"
							/>

							<button
								type="submit"
								className="header__search-btn"
								aria-label="Tìm kiếm"
							>
								<FiSearch size={22} />
							</button>
						</Form>

						{/* Từ khóa bên dưới thanh tìm kiếm */}
						<div className="header__search-keywords">
							{searchKeywords.map((keyword) => (
								<Link
									key={keyword}
									to={`/products?search=${encodeURIComponent(keyword)}`}
								>
									{keyword}
								</Link>
							))}
						</div>
					</div>

					<div className="header__cart">
						<Link to="/cart" aria-label="Giỏ hàng">
							<FiShoppingCart size={30} />
						</Link>
					</div>
				</div>
			</Container>
		</header>
	);
};
