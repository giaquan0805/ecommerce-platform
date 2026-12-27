import { Navigate, Outlet, useLocation } from "react-router";
import { useAuth } from "../context/AuthContext";

type ProtectedRouteProps = {
	roles?: string[];
};

export const ProtectedRoute = ({ roles }: ProtectedRouteProps) => {
	const { user, isAuthenticated } = useAuth();
	const location = useLocation();

	if (!isAuthenticated) {
		return (
			<Navigate
				to="/login"
				replace
				state={{ from: location.pathname + location.search }}
			/>
		);
	}

	if (roles?.length && !roles.some((role) => user?.roles?.includes(role))) {
		return <Navigate to="/" replace />;
	}

	return <Outlet />;
};
