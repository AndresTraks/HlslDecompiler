cbuffer cb : register(b0)
{
	float4x4 view;
	float4x4 proj;
};

static const float4 icb[6] =
{
	float4(-1, -1, 0, 0),
	float4(-1, 1, 0, 0),
	float4(1, 1, 0, 0),
	float4(-1, -1, 0, 0),
	float4(1, 1, 0, 0),
	float4(1, -1, 0, 0),
};

StructuredBuffer<float4> particles : register(t0);

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

VS_OUT main(uint sv_vertexid : SV_VertexID)
{
	VS_OUT o;

	float4 t0 = particles[sv_vertexid / 6];
	float3 t1 = float3(t0.w * icb[sv_vertexid % 6].xy, 0) + mul(float4(t0.xyz, 1), (float4x3)view);
	o.sv_position = mul(float4(t1, 1), proj);
	o.texcoord = 0.5 * icb[sv_vertexid % 6].xy + 0.5;

	return o;
}
