float4 k;

struct GS_IN
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
	float2 texcoord : TEXCOORD;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
	float2 texcoord : TEXCOORD;
};

[maxvertexcount(6)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[loop]
	for (int j = 0; j < 3; j++) {
		o.sv_position = i[j].sv_position * k.x + k;
		o.normal = normalize(i[j].normal + k.xyz);
		o.texcoord = k.zw * i[j].texcoord;
		stream.Append(o);
	}
	stream.RestartStrip();
	[loop]
	for (int n = 2; n >= 0; n--) {
		o.sv_position = i[n].sv_position - k;
		o.normal = -i[n].normal;
		o.texcoord = i[n].texcoord + k.xy;
		stream.Append(o);
	}
}
