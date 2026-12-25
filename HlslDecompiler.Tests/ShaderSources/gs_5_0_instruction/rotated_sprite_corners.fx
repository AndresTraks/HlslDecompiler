cbuffer C : register(b0)
{
	float4x4 view;
	float4x4 proj;
	float size;
};

struct GS_IN
{
	float3 position : POSITION;
	float texcoord : TEXCOORD;
	uint texcoord1 : TEXCOORD1;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	uint sv_rendertargetarrayindex : SV_RenderTargetArrayIndex;
};

[maxvertexcount(4)]
void main(point GS_IN i[1], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	float4 r0;
	float4 r1;
	float4 r2;
	float3 r3;
	r0.zw = float2(0, 0);
	r1.x = sin(i[0].texcoord);
	r2.x = cos(i[0].texcoord);
	r3.z = r1.x;
	r3.y = r2.x;
	r3.x = -(r1.x);
	r1.x = dot(float2(-1, -1), r3.yz);
	r1.y = dot(float2(-1, -1), r3.xy);
	r0.xy = r1.xy * size;
	r1.xyz = i[0].position.xyz;
	r1.w = 1;
	r2.x = dot(r1, transpose(view)[0]);
	r2.y = dot(r1, transpose(view)[1]);
	r2.z = dot(r1, transpose(view)[2]);
	r2.w = dot(r1, transpose(view)[3]);
	r0 = r0 + r2;
	r1.x = dot(r0, transpose(proj)[0]);
	o.sv_position.x = r1.x;
	r1.x = dot(r0, transpose(proj)[1]);
	o.sv_position.y = r1.x;
	r1.x = dot(r0, transpose(proj)[2]);
	r0.x = dot(r0, transpose(proj)[3]);
	o.sv_position.z = r1.x;
	o.sv_position.w = r0.x;
	o.texcoord = float2(0, 0);
	o.sv_rendertargetarrayindex = i[0].texcoord1;
	stream.Append(o);
	r0.zw = float2(0, 0);
	r1.x = dot(float2(-1, 1), r3.yz);
	r1.y = dot(float2(-1, 1), r3.xy);
	r0.xy = r1.xy * size;
	r0 = r0 + r2;
	r1.x = dot(r0, transpose(proj)[0]);
	o.sv_position.x = r1.x;
	r1.x = dot(r0, transpose(proj)[1]);
	o.sv_position.y = r1.x;
	r1.x = dot(r0, transpose(proj)[2]);
	r0.x = dot(r0, transpose(proj)[3]);
	o.sv_position.z = r1.x;
	o.sv_position.w = r0.x;
	o.texcoord = float2(0, 1);
	o.sv_rendertargetarrayindex = i[0].texcoord1;
	stream.Append(o);
	r0.x = dot(float2(1, -1), r3.yz);
	r1.x = dot(float2(1, 1), r3.yz);
	r0.y = dot(float2(1, -1), r3.xy);
	r1.y = dot(float2(1, 1), r3.xy);
	r1.xy = r1.xy * size;
	r0.xy = r0.xy * size;
	r0.zw = float2(0, 0);
	r0 = r0 + r2;
	r3.x = dot(r0, transpose(proj)[0]);
	o.sv_position.x = r3.x;
	r3.x = dot(r0, transpose(proj)[1]);
	o.sv_position.y = r3.x;
	r3.x = dot(r0, transpose(proj)[2]);
	r0.x = dot(r0, transpose(proj)[3]);
	o.sv_position.z = r3.x;
	o.sv_position.w = r0.x;
	o.texcoord = float2(1, 0);
	o.sv_rendertargetarrayindex = i[0].texcoord1;
	stream.Append(o);
	r1.zw = float2(0, 0);
	r0 = r1 + r2;
	r1.x = dot(r0, transpose(proj)[0]);
	o.sv_position.x = r1.x;
	r1.x = dot(r0, transpose(proj)[1]);
	o.sv_position.y = r1.x;
	r1.x = dot(r0, transpose(proj)[2]);
	r0.x = dot(r0, transpose(proj)[3]);
	o.sv_position.z = r1.x;
	o.sv_position.w = r0.x;
	o.texcoord = float2(1, 1);
	o.sv_rendertargetarrayindex = i[0].texcoord1;
	stream.Append(o);
}
