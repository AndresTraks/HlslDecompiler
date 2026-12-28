cbuffer Camera : register(b0)
{
	float4x4 viewProj;
	float3 right;
	float pad0;
	float3 up;
	float pad1;
};

struct Particle
{
	float3 position;
	float size;
	float4 color;
};

StructuredBuffer<Particle> particles : register(t0);

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float4 color : COLOR;
};

VS_OUT main(uint sv_vertexid : SV_VertexID)
{
	VS_OUT o;

	float4 x0[6];

	x0[0].xy = -1;
	x0[1].xy = float2(1, -1);
	x0[2].xy = float2(-1, 1);
	x0[3].xy = float2(-1, 1);
	x0[4].xy = float2(1, -1);
	x0[5].xy = 1;
	uint t0 = sv_vertexid % 6;
	uint t1 = sv_vertexid / 6;
	float2 t2 = x0[t0].xy;
	float3 t3 = particles[t1].size * (t2.x * right + t2.y * up) + particles[t1].position;
	o.sv_position = mul(float4(t3, 1), viewProj);
	o.texcoord = 0.5 * t2 + 0.5;
	o.color = particles[t1].color;

	return o;
}
