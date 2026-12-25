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
	float2 r3;
	r0.x = sin(i[0].texcoord);
	r1.x = cos(i[0].texcoord);
	r1.y = r1.x;
	r1.z = r0.x;
	r1.x = sin(-(i[0].texcoord));
	r0.xy = -(r1.zy) + -(r1.yx);
	r2.xyz = i[0].position.xyz;
	r2.w = 1;
	r3.x = dot(r2, transpose(view)[0]);
	r3.y = dot(r2, transpose(view)[1]);
	r0.xy = r0.xy * size + r3.xy;
	r0.z = dot(r2, transpose(view)[2]);
	r0.w = dot(r2, transpose(view)[3]);
	r1.w = dot(r0, transpose(proj)[0]);
	o.sv_position.x = r1.w;
	r1.w = dot(r0, transpose(proj)[1]);
	o.sv_position.y = r1.w;
	r1.w = dot(r0, transpose(proj)[2]);
	r2.x = dot(r0, transpose(proj)[3]);
	o.sv_position.z = r1.w;
	o.sv_position.w = r2.x;
	o.texcoord = float2(0, 0);
	o.sv_rendertargetarrayindex = i[0].texcoord1;
	stream.Append(o);
	r2 = -(r1.yxzy) + r1.zyyx;
	r1.xy = r1.zy + r1.yx;
	r1.xy = r1.xy * size + r3.xy;
	r0.xy = r2.xy * size + r3.xy;
	r2.xy = r2.zw * size + r3.xy;
	r3.x = dot(r0, transpose(proj)[0]);
	o.sv_position.x = r3.x;
	r3.x = dot(r0, transpose(proj)[1]);
	o.sv_position.y = r3.x;
	r3.x = dot(r0, transpose(proj)[2]);
	r0.x = dot(r0, transpose(proj)[3]);
	r2.zw = r0.zw;
	o.sv_position.z = r3.x;
	o.sv_position.w = r0.x;
	o.texcoord = float2(0, 1);
	o.sv_rendertargetarrayindex = i[0].texcoord1;
	stream.Append(o);
	r0.x = dot(r2, transpose(proj)[0]);
	o.sv_position.x = r0.x;
	r0.x = dot(r2, transpose(proj)[1]);
	o.sv_position.y = r0.x;
	r0.x = dot(r2, transpose(proj)[2]);
	r0.y = dot(r2, transpose(proj)[3]);
	r1.zw = r2.zw;
	o.sv_position.z = r0.x;
	o.sv_position.w = r0.y;
	o.texcoord = float2(1, 0);
	o.sv_rendertargetarrayindex = i[0].texcoord1;
	stream.Append(o);
	r0.x = dot(r1, transpose(proj)[0]);
	o.sv_position.x = r0.x;
	r0.x = dot(r1, transpose(proj)[1]);
	o.sv_position.y = r0.x;
	r0.x = dot(r1, transpose(proj)[2]);
	r0.y = dot(r1, transpose(proj)[3]);
	o.sv_position.z = r0.x;
	o.sv_position.w = r0.y;
	o.texcoord = float2(1, 1);
	o.sv_rendertargetarrayindex = i[0].texcoord1;
	stream.Append(o);
}
