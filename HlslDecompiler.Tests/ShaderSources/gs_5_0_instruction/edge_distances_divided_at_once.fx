cbuffer cb : register(b0)
{
	float2 viewport;
};

struct GS_IN
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
	float3 texcoord : TEXCOORD;
};

[maxvertexcount(3)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	float4 r0;
	float4 r1;
	float2 r2;
	o.sv_position = i[0].sv_position;
	o.normal = i[0].normal.xyz;
	r0.xy = viewport.xy * i[1].sv_position.xy;
	r0.xy = r0.xy / i[1].sv_position.ww;
	r0.zw = viewport.xy * i[2].sv_position.xy;
	r0.zw = r0.zw / i[2].sv_position.ww;
	r1.xy = -(r0.xy) + r0.zw;
	r1.x = dot(r1.xy, r1.xy);
	r1.x = sqrt(r1.x);
	r2 = viewport.xy * i[0].sv_position.xy;
	r2 = r2.xy / i[0].sv_position.ww;
	r0 = r0 + -(r2.xyxy);
	r1.w = r0.x * r0.w;
	r1.w = r0.z * r0.y + -(r1.w);
	r0.z = dot(r0.zw, r0.zw);
	r0.x = dot(r0.xy, r0.xy);
	r1.yz = sqrt(r0.zx);
	r0.xyz = abs(r1.www) / r1.xyz;
	o.texcoord.x = r0.x;
	o.texcoord.yz = float2(0, 0);
	stream.Append(o);
	o.sv_position = i[1].sv_position;
	o.normal = i[1].normal.xyz;
	o.texcoord.xz = float2(0, 0);
	o.texcoord.y = r0.y;
	stream.Append(o);
	o.sv_position = i[2].sv_position;
	o.normal = i[2].normal.xyz;
	o.texcoord.xy = float2(0, 0);
	o.texcoord.z = r0.z;
	stream.Append(o);
}
