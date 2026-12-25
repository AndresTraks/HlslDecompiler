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
	float2 r1;
	float4 r2;
	o.sv_position = i[0].sv_position;
	o.texcoord = i[0].texcoord.xy;
	r0.xy = viewport.xy * i[1].sv_position.xy;
	r0.xy = r0.xy / i[1].sv_position.ww;
	r1 = viewport.xy * i[2].sv_position.xy;
	r0.zw = r1.xy / i[2].sv_position.ww;
	r1 = -(r0.xy) + r0.zw;
	r1.x = dot(r1.xy, r1.xy);
	r1.x = sqrt(r1.x);
	r2 = viewport.xyxy * i[0].sv_position.xyxy;
	r2 = r2 / i[0].sv_position.w;
	r0 = r0 + -(r2);
	r1.y = r0.w * r0.x;
	r1.y = r0.y * r0.z + -(r1.y);
	r1.x = abs(r1.y) / r1.x;
	o.texcoord1.x = r1.x;
	o.texcoord1.yz = float2(0, 0);
	stream.Append(o);
	o.sv_position = i[1].sv_position;
	o.texcoord = i[1].texcoord.xy;
	o.texcoord1.xz = float2(0, 0);
	r0.x = dot(r0.xy, r0.xy);
	r0.y = dot(r0.zw, r0.zw);
	r2.xy = sqrt(r0.xy);
	r0.xy = abs(r1.yy) / r2.xy;
	o.texcoord1.y = r0.y;
	stream.Append(o);
	o.sv_position = i[2].sv_position;
	o.texcoord = i[2].texcoord.xy;
	o.texcoord1.xy = float2(0, 0);
	o.texcoord1.z = r0.x;
	stream.Append(o);
}
