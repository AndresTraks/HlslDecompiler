cbuffer Angles : register(b0)
{
	min16float limit;
};

float2 main(min16float a : A) : SV_Target
{
	float t0 = abs((float)a);
	float t1 = t0 * (t0 * (-0.0187292993 * t0 + 0.0742610022) - 0.212114394) + 1.57072878;
	float t2 = abs((float)limit);
	float t3 = t2 * (t2 * (-0.0187292993 * t2 + 0.0742610022) - 0.212114394) + 1.57072878;
	float t4 = sqrt(1 - t2);
	return float2(t1 * sqrt(1 - t0) + (a < 0 ? -2 * t1 * sqrt(1 - t0) + 3.14159274 : 0), t3 * t4 + (limit < 0 ? -2 * t3 * t4 + 3.14159274 : 0));
}
