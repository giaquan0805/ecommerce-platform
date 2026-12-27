import { FiShoppingBag } from "react-icons/fi";
import { Link, NavLink } from "react-router";

export interface ManagementMenuItem {
	label: string;
	path: string;
	icon: string;
	end?: boolean;
}

interface ManagementSidebarProps {
	title: string;
	homePath: string;
	menuItems: ManagementMenuItem[];
}

export const ManagementSidebar = ({
	title,
	homePath,
	menuItems,
}: ManagementSidebarProps) => {
	return (
		<aside
			className="app-sidebar bg-body-secondary shadow"
			data-bs-theme="dark"
		>
			<div className="sidebar-brand">
				<Link to={homePath} className="brand-link" title={title}>
					<FiShoppingBag size={30} className="me-2 flex-shrink-0 text-white" />

					<span className="brand-text fw-semibold">FASHION AI</span>
				</Link>
			</div>

			<div className="sidebar-wrapper">
				<nav className="mt-2">
					<ul className="nav sidebar-menu flex-column">
						{menuItems.map((item) => (
							<li className="nav-item" key={item.path}>
								<NavLink
									to={item.path}
									end={item.end}
									className={({ isActive }) =>
										`nav-link${isActive ? " active" : ""}`
									}
								>
									<i className={`nav-icon bi ${item.icon}`}></i>
									<p>{item.label}</p>
								</NavLink>
							</li>
						))}
					</ul>
				</nav>
			</div>
		</aside>
	);
};
