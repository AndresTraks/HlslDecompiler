float fov;
float exposure;
float fogDensity;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
	float3 color : COLOR;
};

float4 main(PS_IN i) : SV_Target
{
	float2 t0 = 2 * i.texcoord - 1;
	float2 t1 = tan(i.texcoord.y * fov) * t0;
	return float4(exp(-i.texcoord1 * fogDensity) * tanh(i.color * exposure), (cosh(t0.x) - 1) * sinh(t0.y) + t1.y * t1.x);
}
