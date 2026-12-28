cbuffer cb : register(b0)
{
	float dt;
	uint spawn;
};

struct GS_IN
{
	float4 position : POSITION;
	float texcoord : TEXCOORD;
};

struct GS_OUT
{
	float4 position : POSITION;
	float texcoord : TEXCOORD;
};

[maxvertexcount(8)]
void main(point GS_IN i[1], inout PointStream<GS_OUT> stream)
{
	GS_OUT o;

	float t0 = i[0].texcoord - dt;
	if (t0 > 0) {
		o.position = i[0].position;
		o.texcoord = t0;
		stream.Append(o);
	}
	if (i[0].texcoord > 10) {
		for (uint t1 = 0; t1 < 7 && t1 < spawn; t1++) {
			o.position = float4(i[0].position.x + (float)t1, i[0].position.yzw);
			o.texcoord = 5;
			stream.Append(o);
		}
	}
}
