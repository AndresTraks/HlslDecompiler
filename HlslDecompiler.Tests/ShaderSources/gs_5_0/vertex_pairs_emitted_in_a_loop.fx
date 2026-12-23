cbuffer C : register(b0)
{
	float len;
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
};

[maxvertexcount(6)]
void main(triangle GS_IN i[3], inout LineStream<GS_OUT> stream)
{
	GS_OUT o;

	[unroll]
	for (int k = 0; k <= 2; k++) {
		o.sv_position = i[k].sv_position;
		o.normal = i[k].normal;
		stream.Append(o);
		o.sv_position = float4(i[k].normal * len + i[k].sv_position.xyz, i[k].sv_position.w);
		o.normal = i[k].normal;
		stream.Append(o);
		stream.RestartStrip();
	}
}
