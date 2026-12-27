import { useEffect, useState, type ReactNode } from "react";
import { Outlet } from "react-router";
import { ManagementHeader } from "../shared/components/management/ManagementHeader";
import {
	ManagementSidebar,
	type ManagementMenuItem,
} from "../shared/components/management/ManagementSidebar";
import { ManagementFooter } from "../shared/components/management/ManagementFooter";

import "bootstrap-icons/font/bootstrap-icons.css";

interface ManagementLayoutProps {
	title: string;
	homePath: string;
	menuItems: ManagementMenuItem[];
	toolbar?: ReactNode;
}

export const ManagementLayout = ({
	title,
	homePath,
	menuItems,
	toolbar,
}: ManagementLayoutProps) => {
	const [sidebarOpen, setSidebarOpen] = useState(
		() => window.innerWidth >= 992,
	);

	useEffect(() => {
		const stylesheet = document.createElement("link");

		stylesheet.rel = "stylesheet";
		stylesheet.href = "/adminlte/css/adminlte.min.css";

		document.head.appendChild(stylesheet);

		const bodyClasses = [
			"layout-fixed",
			"sidebar-expand-lg",
			"bg-body-tertiary",
			"app-loaded",
		];

		document.body.classList.add(...bodyClasses);

		return () => {
			stylesheet.remove();
			document.body.classList.remove(...bodyClasses);
		};
	}, []);

	useEffect(() => {
		document.body.classList.toggle("sidebar-collapse", !sidebarOpen);

		document.body.classList.toggle("sidebar-open", sidebarOpen);

		return () => {
			document.body.classList.remove("sidebar-collapse", "sidebar-open");
		};
	}, [sidebarOpen]);

	return (
		<div className="app-wrapper">
			<ManagementHeader
				title={title}
				onToggleSidebar={() => setSidebarOpen((prev) => !prev)}
			/>

			<ManagementSidebar
				title={title}
				homePath={homePath}
				menuItems={menuItems}
			/>

			<main className="app-main">
				{toolbar}
				<Outlet />
			</main>

			<ManagementFooter />

			{sidebarOpen && (
				<div
					className="position-fixed top-0 start-0 w-100 h-100 bg-dark bg-opacity-50 d-lg-none"
					style={{ zIndex: 1037 }}
					onClick={() => setSidebarOpen(false)}
				/>
			)}
		</div>
	);
};
