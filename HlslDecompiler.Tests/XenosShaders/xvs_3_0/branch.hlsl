bool b : register(b0);
float4x4 m;

struct VS_IN
{
	float4 position : POSITION;
	float3 normal : NORMAL;
};

float4 main(VS_IN i) : POSITION
{
	float4 t0 = mul(i.position, m);
	[branch]
	if (b) {
		t0.zyx += i.normal.zyx;
	}
	return t0;
}
