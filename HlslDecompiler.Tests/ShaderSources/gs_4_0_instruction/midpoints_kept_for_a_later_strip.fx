cbuffer C : register(b0)
{
	float4x4 viewProj;
};

struct GS_IN
{
	float3 position : POSITION;
	float2 texcoord : TEXCOORD;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

[maxvertexcount(8)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	float4 r0;
	float4 r1;
	float4 r2;
	float2 r3;
	float4 r4;
	r0.xyz = i[0].position.xyz;
	r0.w = 1;
	r1.x = dot(r0, transpose(viewProj)[0]);
	o.sv_position.x = r1.x;
	r1.x = dot(r0, transpose(viewProj)[1]);
	o.sv_position.y = r1.x;
	r1.x = dot(r0, transpose(viewProj)[2]);
	r0.x = dot(r0, transpose(viewProj)[3]);
	o.sv_position.z = r1.x;
	o.sv_position.w = r0.x;
	o.texcoord = i[0].texcoord.xy;
	stream.Append(o);
	r0.xyz = i[1].position.xyz + i[0].position.xyz;
	r0.xyz = r0.xyz * float3(0.5, 0.5, 0.5);
	r0.w = 1;
	r1.x = dot(r0, transpose(viewProj)[0]);
	o.sv_position.x = r1.x;
	r1.y = dot(r0, transpose(viewProj)[1]);
	o.sv_position.y = r1.y;
	r1.z = dot(r0, transpose(viewProj)[2]);
	r0.x = dot(r0, transpose(viewProj)[3]);
	o.sv_position.z = r1.z;
	o.sv_position.w = r0.x;
	r0.yz = i[1].texcoord.xy + i[0].texcoord.xy;
	r0.yz = r0.yz * float2(0.5, 0.5);
	o.texcoord = r0.yz;
	stream.Append(o);
	r2.xyz = i[0].position.xyz + i[2].position.xyz;
	r2.xyz = r2.xyz * float3(0.5, 0.5, 0.5);
	r2.w = 1;
	r0.w = dot(r2, transpose(viewProj)[0]);
	o.sv_position.x = r0.w;
	r0.w = dot(r2, transpose(viewProj)[1]);
	o.sv_position.y = r0.w;
	r0.w = dot(r2, transpose(viewProj)[2]);
	r1.w = dot(r2, transpose(viewProj)[3]);
	o.sv_position.z = r0.w;
	o.sv_position.w = r1.w;
	r2.xy = i[0].texcoord.xy + i[2].texcoord.xy;
	r2.xy = r2.xy * float2(0.5, 0.5);
	o.texcoord = r2.xy;
	stream.Append(o);
	r2.xyz = i[2].position.xyz + i[1].position.xyz;
	r2.xyz = r2.xyz * float3(0.5, 0.5, 0.5);
	r2.w = 1;
	r0.w = dot(r2, transpose(viewProj)[0]);
	o.sv_position.x = r0.w;
	r1.w = dot(r2, transpose(viewProj)[1]);
	o.sv_position.y = r1.w;
	r3.x = dot(r2, transpose(viewProj)[2]);
	r2.x = dot(r2, transpose(viewProj)[3]);
	o.sv_position.z = r3.x;
	o.sv_position.w = r2.x;
	r2.yz = i[2].texcoord.xy + i[1].texcoord.xy;
	r2.yz = r2.yz * float2(0.5, 0.5);
	o.texcoord = r2.yz;
	stream.Append(o);
	r4.xyz = i[2].position.xyz;
	r4.w = 1;
	r2.w = dot(r4, transpose(viewProj)[0]);
	o.sv_position.x = r2.w;
	r2.w = dot(r4, transpose(viewProj)[1]);
	o.sv_position.y = r2.w;
	r2.w = dot(r4, transpose(viewProj)[2]);
	r3.y = dot(r4, transpose(viewProj)[3]);
	o.sv_position.z = r2.w;
	o.sv_position.w = r3.y;
	o.texcoord = i[2].texcoord.xy;
	stream.Append(o);
	stream.RestartStrip();
	o.sv_position.x = r1.x;
	o.sv_position.y = r1.y;
	o.sv_position.z = r1.z;
	o.sv_position.w = r0.x;
	o.texcoord = r0.yz;
	stream.Append(o);
	r4.xyz = i[1].position.xyz;
	r4.w = 1;
	r0.x = dot(r4, transpose(viewProj)[0]);
	o.sv_position.x = r0.x;
	r0.x = dot(r4, transpose(viewProj)[1]);
	o.sv_position.y = r0.x;
	r0.x = dot(r4, transpose(viewProj)[2]);
	r0.y = dot(r4, transpose(viewProj)[3]);
	o.sv_position.z = r0.x;
	o.sv_position.w = r0.y;
	o.texcoord = i[1].texcoord.xy;
	stream.Append(o);
	o.sv_position.x = r0.w;
	o.sv_position.y = r1.w;
	o.sv_position.z = r3.x;
	o.sv_position.w = r2.x;
	o.texcoord = r2.yz;
	stream.Append(o);
}
