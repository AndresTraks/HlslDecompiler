float4 factors;

float4 main() : SV_Target
{
	float4 t0 = clamp(factors, 1, 64);
	int4 t1 = asint(t0) & 2139095040;
	return 3 * asfloat(asint(t0) & 8388607 ? t1 + 8388608 : t1) + t0 + asfloat(t1);
}
