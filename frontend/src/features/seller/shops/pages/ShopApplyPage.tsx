import { Navigate } from "react-router";
import { Container } from "react-bootstrap";

import { useAuth } from "../../../auth/context/AuthContext";
import { SellerShopsPage } from "./SellerShopsPage";

export const ShopApplyPage = () => {
	const { user } = useAuth();

	if (user?.roles?.includes("Seller")) {
		return <Navigate to="/seller" replace />;
	}

	return (
		<Container className="py-4">
			<SellerShopsPage />
		</Container>
	);
};
