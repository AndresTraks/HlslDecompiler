float4 factors;

float4 main() : SV_Target
{
	float4 o;

	int4 r0;
	int4 r1;
	int4 r2;
	int4 r3;
	r0 = asint(max(factors, float4(1, 1, 1, 1)));
	r0 = asint(min(asfloat(r0), float4(64, 64, 64, 64)));
	r1 = r0 & int4(8388607, 8388607, 8388607, 8388607);
	r2 = r0 & int4(2139095040, 2139095040, 2139095040, 2139095040);
	r3 = r2 + int4(8388608, 8388608, 8388608, 8388608);
	r1 = (r1 != 0) ? r3 : r2;
	r0 = asint(asfloat(r1) * float4(3, 3, 3, 3) + asfloat(r0));
	o = asfloat(r2) + asfloat(r0);

	return o;
}
