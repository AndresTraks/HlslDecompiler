RWTexture2D<float4> uav1 : register(u3);
RWTexture1D<float4> uav2 : register(u5);

struct PS_IN
{
	nointerpolation uint2 a : A;
	nointerpolation uint2 b : B;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0 = uav2[i.b.x];
	r1 = uav2[i.a.x];
	r2 = uav1[i.b];
	r0 = r0 + r2;
	r0 = r1 + r0;
	uav2[i.b.x] = r0;
	o = r0;

	return o;
}
