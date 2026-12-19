cbuffer C : register(b0)
{
	int bias;
};

Texture2D<uint2> t;

int4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	int2 t0 = t.Load(int3((int2)sv_position.xy, 0)).xy - bias;
	int2 t1 = abs(t0);
	int2 t2 = (uint2)t1 >> 1;
	return int4((t0 ^ 2) & -2147483648 ? -t2 : t2, t1.y < t1.x ? 1 : 0, sign(t0.x - t0.y));
}
