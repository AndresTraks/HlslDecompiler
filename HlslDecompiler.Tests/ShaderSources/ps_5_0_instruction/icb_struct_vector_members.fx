static const float4 icb[6] =
{
	float4(1, 2, 0, 0),
	float4(3, 0, 0, 0),
	float4(4, 5, 6, 0),
	float4(7, 8, 0, 0),
	float4(9, 0, 0, 0),
	float4(10, 11, 12, 0),
};

float4 main(nointerpolation uint idx : IDX) : SV_Target
{
	float4 o;

	int r0;
	float4 r1;
	r0 = idx * 3;
	r1.xy = icb[r0.x].xy + icb[r0.x + 1].xx;
	r1.zw = icb[r0.x + 2].xy;
	o = r1 + icb[r0.x + 2].z;

	return o;
}
