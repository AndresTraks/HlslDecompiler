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

	int4 r0;
	int3 r1;
	float4 r2;
	float4 x0[6];
	x0[0].xy = float2(-1, -1);
	x0[1].xy = float2(1, -1);
	x0[2].xy = float2(-1, 1);
	x0[3].xy = float2(-1, 1);
	x0[4].xy = float2(1, -1);
	x0[5].xy = float2(1, 1);
	r0.x = (uint)sv_vertexid / 6;
	r1.x = (uint)sv_vertexid % 6;
	r0.yz = asint(x0[r1.x].xy);
	r1 = asint(asfloat(r0.zzz) * up.xyz);
	r1 = asint(right.xyz * asfloat(r0.yyy) + asfloat(r1.xyz));
	o.texcoord = asfloat(r0.yz) * float2(0.5, 0.5) + float2(0.5, 0.5);
	r2 = float4(particles[r0.x].position, particles[r0.x].size);
	o.color = particles[r0.x].color;
	r0.xyz = asint(asfloat(r1.xyz) * r2.www + r2.xyz);
	r0.w = 1065353216;
	o.sv_position.x = dot(asfloat(r0), transpose(viewProj)[0]);
	o.sv_position.y = dot(asfloat(r0), transpose(viewProj)[1]);
	o.sv_position.z = dot(asfloat(r0), transpose(viewProj)[2]);
	o.sv_position.w = dot(asfloat(r0), transpose(viewProj)[3]);

	return o;
}
