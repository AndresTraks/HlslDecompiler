struct Element
{
	min16int i;
	min16int j;
	min16uint u;
	min16uint v;
};

StructuredBuffer<Element> elements : register(t0);

min16float2 main(nointerpolation int index : INDEX) : SV_Target
{
	min16int2 t0 = int2(elements[index].i, elements[index].j);
	return float2((min16float)(int)(t0.x + elements[index].u + t0.y + elements[index].v), (min16float)(uint)(t0.x + t0.y));
}
