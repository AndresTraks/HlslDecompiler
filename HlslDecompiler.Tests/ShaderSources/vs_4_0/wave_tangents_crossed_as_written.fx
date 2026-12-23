cbuffer C : register(b0)
{
	float4x4 viewProj;
	float time;
	float4 wave[4];
};

struct VS_IN
{
	float3 position : POSITION;
	float2 texcoord : TEXCOORD;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
	float2 texcoord : TEXCOORD;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float3 t0 = i.position;
	float3 t1 = float3(0, 0, 1);
	float3 t2 = float3(1, 0, 0);
	[unroll]
	for (int i_ = 0; i_ < 4; i_++) {
		float2 t3 = normalize(wave[i_].xy);
		float t4 = 6.28318548 / wave[i_].w;
		float t5 = t4 * (-sqrt(9.80000019 / t4) * time + dot(t3, i.position.xz));
		float t6 = sin(t5);
		float t7 = cos(t5);
		float t8 = wave[i_].z / t4;
		float2 t9 = t3 * -t3.x * wave[i_].z;
		float2 t10 = t3 * wave[i_].z;
		float2 t11 = t3 * t8;
		t0 += float3(t7 * t11.x, t6 * t8, t7 * t11.y);
		t1 += float3(t6 * t9.y, t7 * t10.y, t3.y * -t3.y * wave[i_].z * t6);
		t2 += float3(t6 * t9.x, t7 * t10.x, t6 * t9.y);
	}
	o.sv_position = mul(float4(t0, 1), viewProj);
	o.normal = normalize(cross(t1, t2));
	o.texcoord = i.texcoord;

	return o;
}
