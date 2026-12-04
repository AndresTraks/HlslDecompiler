RWTexture2D<float4> uav1 : register(u3);
RWTexture1D<float4> uav2 : register(u5);

struct PS_IN
{
	nointerpolation uint2 a : A;
	nointerpolation uint2 b : B;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = uav2[i.b.x] + uav1[i.b] + uav2[i.a.x];
	uav2[i.b.x] = t0;
	return t0;
}
