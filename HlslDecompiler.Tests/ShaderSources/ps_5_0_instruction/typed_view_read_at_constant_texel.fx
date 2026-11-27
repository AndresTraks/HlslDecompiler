RWTexture2D<float4> history : register(u1);

float4 main(float4 color : COLOR) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	r0 = history[int2(0, 0)];
	r1 = history[int2(3, 2)];
	o = color * r0 + r1;

	return o;
}
