cbuffer C : register(b0)
{
	float4x4 viewProj;
	float time;
	float4 waves[3];
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
};

VS_OUT main(float3 position : POSITION)
{
	VS_OUT o;

	float t0 = position.y;
	float2 t1 = 0;
	[unroll]
	for (int i = 0; i < 3; i++) {
		float t2 = dot(waves[i].xy, position.xz) * waves[i].z + time;
		float t3 = cos(t2) * waves[i].w * waves[i].z;
		t0 += sin(t2) * waves[i].w;
		t1 -= t3 * waves[i].xy;
	}
	o.sv_position = mul(float4(position.x, t0, position.z, 1), viewProj);
	o.normal = normalize(float3(t1.x, 1, t1.y));

	return o;
}
