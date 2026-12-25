cbuffer C : register(b0)
{
	float2 viewport;
};

struct GS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

[maxvertexcount(3)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	float4 r0;
	float3 r1;
	o.sv_position = i[0].sv_position;
	o.texcoord = i[0].texcoord.xy;
	r0.xy = viewport.xy * i[1].sv_position.xy;
	r0.xy = r0.xy / i[1].sv_position.ww;
	r0.zw = viewport.xy * i[2].sv_position.xy;
	r0.zw = r0.zw / i[2].sv_position.ww;
	r1.xy = -(r0.xy) + r0.zw;
	r1.x = dot(r1.xy, r1.xy);
	r1.x = sqrt(r1.x);
	r1.yz = viewport.xy * i[0].sv_position.xy;
	r1.yz = r1.yz / i[0].sv_position.ww;
	r0 = r0 + -(r1.yzyz);
	r1.y = r0.x * r0.w;
	r1.y = r0.z * r0.y + -(r1.y);
	r0.z = dot(r0.zw, r0.zw);
	r0.z = sqrt(r0.z);
	r0.x = dot(r0.xy, r0.xy);
	r0.x = sqrt(r0.x);
	r0.xz = abs(r1.yy) / r0.xz;
	r0.y = abs(r1.y) / r1.x;
	o.texcoord1.x = r0.y;
	o.texcoord1.yz = float2(0, 0);
	stream.Append(o);
	o.sv_position = i[1].sv_position;
	o.texcoord = i[1].texcoord.xy;
	o.texcoord1.xz = float2(0, 0);
	o.texcoord1.y = r0.z;
	stream.Append(o);
	o.sv_position = i[2].sv_position;
	o.texcoord = i[2].texcoord.xy;
	o.texcoord1.xy = float2(0, 0);
	o.texcoord1.z = r0.x;
	stream.Append(o);
}
