import { Link, useNavigate } from "react-router";
import { useAuth } from "../../../features/auth/context/AuthContext";

interface ManagementHeaderProps {
	title: string;
	onToggleSidebar: () => void;
}

export const ManagementHeader = ({
	title,
	onToggleSidebar,
}: ManagementHeaderProps) => {
	const { logoutUser } = useAuth();
	const navigate = useNavigate();

	const handleLogout = () => {
		logoutUser();
		navigate("/login");
	};

	return (
		<nav className="app-header navbar navbar-expand bg-body">
			<div className="container-fluid">
				<ul className="navbar-nav">
					<li className="nav-item">
						<button
							type="button"
							className="nav-link"
							onClick={onToggleSidebar}
							aria-label="Đóng mở menu"
						>
							<i className="bi bi-list"></i>
						</button>
					</li>

					<li className="nav-item d-none d-md-block">
						<span className="nav-link">{title}</span>
					</li>
				</ul>

				<ul className="navbar-nav ms-auto">
					<li className="nav-item">
						<Link to="/" className="nav-link">
							<i className="bi bi-house me-2"></i>
							Về trang chủ
						</Link>
					</li>

					<li className="nav-item">
						<button type="button" className="nav-link" onClick={handleLogout}>
							<i className="bi bi-box-arrow-right me-2"></i>
							Đăng xuất
						</button>
					</li>
				</ul>
			</div>
		</nav>
	);
};
