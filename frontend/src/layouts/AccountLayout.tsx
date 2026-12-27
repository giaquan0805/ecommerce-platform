import { NavLink, Outlet, Link } from "react-router";
import { useQuery } from "@tanstack/react-query";

import { useAuth } from "../features/auth/context/AuthContext";
import { userProfileApi } from "../features/users/api/userProfileApi";

import "bootstrap-icons/font/bootstrap-icons.css";
import "../styles/account.css";

const menuItems = [
	{
		label: "Hồ sơ cá nhân",
		path: "/account/profile",
		icon: "bi-person",
	},
	{
		label: "Địa chỉ nhận hàng",
		path: "/account/addresses",
		icon: "bi-geo-alt",
	},
	{
		label: "Đơn mua",
		path: "/orders",
		icon: "bi-receipt",
	},
	{
		label: "Lịch sử thử đồ AI",
		path: "/account/try-on-history",
		icon: "bi-clock-history",
	},
];

export const AccountLayout = () => {
	const { user } = useAuth();

	const { data: profile } = useQuery({
		queryKey: ["user-profile", user?.userId],
		queryFn: userProfileApi.getProfile,
		enabled: Boolean(user?.userId),
	});

	const displayName =
		profile?.fullName || user?.fullName || user?.userName || "Tài khoản";

	const avatarUrl = profile ? profile.avatarUrl : user?.avatarUrl;

	return (
		<div className="container py-4">
			<div className="account-layout">
				<aside className="account-sidebar">
					<div className="account-user">
						{avatarUrl ? (
							<img
								src={avatarUrl}
								alt="Ảnh đại diện"
								className="account-user__avatar"
							/>
						) : (
							<div className="account-user__avatar account-user__placeholder">
								<i className="bi bi-person" />
							</div>
						)}

						<div className="account-user__info">
							<div className="account-user__name">{displayName}</div>

							<Link to="/account/profile" className="account-user__edit">
								<i className="bi bi-pencil me-1" />
								Sửa hồ sơ
							</Link>
						</div>
					</div>

					<nav className="account-menu" aria-label="Quản lý tài khoản">
						<div className="account-menu__title">Tài khoản của tôi</div>

						{menuItems.map((item) => (
							<NavLink
								key={item.path}
								to={item.path}
								className={({ isActive }) =>
									`account-menu__link ${isActive ? "active" : ""}`
								}
							>
								<i className={`bi ${item.icon}`} />
								<span>{item.label}</span>
							</NavLink>
						))}
					</nav>
				</aside>

				<div className="account-content">
					<Outlet />
				</div>
			</div>
		</div>
	);
};
