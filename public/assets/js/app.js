(() => {
  const toast = document.querySelector('.toast');
  let toastTimer;
  const notify = (message) => {
    if (!toast) return;
    toast.textContent = message;
    toast.classList.add('show');
    window.clearTimeout(toastTimer);
    toastTimer = window.setTimeout(() => toast.classList.remove('show'), 2600);
  };

  const menuButton = document.querySelector('.menu-toggle');
  const nav = document.querySelector('.main-nav');
  menuButton?.addEventListener('click', () => {
    const open = menuButton.getAttribute('aria-expanded') !== 'true';
    menuButton.setAttribute('aria-expanded', String(open));
    nav?.classList.toggle('is-open', open);
    menuButton.setAttribute('aria-label', open ? 'بستن فهرست' : 'باز کردن فهرست');
  });
  nav?.querySelectorAll('a').forEach((link) => link.addEventListener('click', () => {
    nav.classList.remove('is-open');
    menuButton?.setAttribute('aria-expanded', 'false');
  }));

  const storedStories = (() => { try { return JSON.parse(localStorage.getItem('nabz-saved') || '[]'); } catch { return []; } })();
  const savedStories = new Set(storedStories);
  document.querySelectorAll('.save-button').forEach((button) => {
    const isSaved = savedStories.has(location.pathname + '#featured');
    button.setAttribute('aria-pressed', String(isSaved));
    button.addEventListener('click', () => {
      const key = location.pathname + '#featured';
      if (savedStories.has(key)) {
        savedStories.delete(key);
        button.setAttribute('aria-pressed', 'false');
        notify('از فهرست ذخیره‌شده‌ها برداشته شد.');
      } else {
        savedStories.add(key);
        button.setAttribute('aria-pressed', 'true');
        notify('این روایت برای بعد ذخیره شد.');
      }
      localStorage.setItem('nabz-saved', JSON.stringify([...savedStories]));
      document.querySelectorAll('.save-button').forEach((item) => item.setAttribute('aria-pressed', button.getAttribute('aria-pressed')));
    });
  });

  document.querySelectorAll('.share-button,.copy-link').forEach((button) => button.addEventListener('click', async () => {
    try {
      await navigator.clipboard.writeText(location.href);
      notify('لینک روایت کپی شد.');
    } catch {
      notify('آدرس صفحه را از نوار مرورگر کپی کنید.');
    }
  }));

  document.querySelector('.newsletter-form')?.addEventListener('submit', (event) => {
    event.preventDefault();
    const email = new FormData(event.currentTarget).get('email');
    if (!email) return;
    const members = new Set(JSON.parse(localStorage.getItem('nabz-newsletter') || '[]'));
    members.add(String(email).trim().toLowerCase());
    localStorage.setItem('nabz-newsletter', JSON.stringify([...members]));
    event.currentTarget.reset();
    notify('به نامه‌ی هفتگی نبض خوش آمدید.');
  });

  const stories = [
    { title: 'شهرهای آرام‌تر، زندگی‌های پررنگ‌تر؛ آینده از پیاده‌رو می‌گذرد', category: 'جامعه', author: 'مینا رستگار', time: '۸ دقیقه مطالعه', image: 'hero-city.jpg', terms: 'شهر شهری جامعه پیاده رو زندگی' },
    { title: 'هوش مصنوعی وقتی به زبان مادری حرف می‌زند', category: 'فناوری', author: 'سارا نیک‌پی', time: '۵ دقیقه مطالعه', image: 'story-tech.jpg', terms: 'فناوری هوش مصنوعی زبان آینده' },
    { title: 'کتاب‌فروشی‌های کوچک، پناهگاه‌های بزرگ محله', category: 'فرهنگ', author: 'آرش شریفی', time: '۶ دقیقه مطالعه', image: 'story-art.jpg', terms: 'کتاب فرهنگ محله کتابفروشی' },
    { title: 'هنرِ کم‌کردن؛ خانه‌ای برای چیزهای مهم', category: 'زندگی', author: 'نازنین فرهمند', time: '۴ دقیقه مطالعه', image: 'story-work.jpg', terms: 'زندگی خانه آرامش تمرکز' },
    { title: 'دریا را از نو بشنو؛ روایت ساحل‌هایی که زنده می‌مانند', category: 'محیط‌زیست', author: 'مریم دریایی', time: '۷ دقیقه مطالعه', image: 'story-coast.jpg', terms: 'دریا محیط زیست ساحل طبیعت' },
    { title: 'گالری‌ها از دیوار بیرون آمده‌اند؛ هنر در شهر چه می‌کند؟', category: 'فرهنگ', author: 'آرش شریفی', time: '۶ دقیقه مطالعه', image: 'story-art.jpg', terms: 'فرهنگ گالری هنر شهر' },
    { title: 'از شلوغی تا تمرکز؛ دوباره برای خودمان وقت بسازیم', category: 'زندگی', author: 'نازنین فرهمند', time: '۴ دقیقه مطالعه', image: 'story-work.jpg', terms: 'زندگی تمرکز زمان روزمره' },
    { title: 'آینده‌ای که با هم می‌سازیم؛ فناوری و مسئولیت جمعی', category: 'فناوری', author: 'سارا نیک‌پی', time: '۹ دقیقه مطالعه', image: 'story-tech.jpg', terms: 'فناوری آینده جامعه مسئولیت' }
  ];
  const searchForm = document.querySelector('.search-form');
  const queryInput = document.querySelector('#q');
  const runSearch = (query) => {
    if (!searchForm || !query) return;
    const normalized = query.trim().toLocaleLowerCase('fa');
    if (!normalized) return;
    const matches = stories.filter((story) => `${story.title} ${story.category} ${story.author} ${story.terms}`.toLocaleLowerCase('fa').includes(normalized));
    const results = document.querySelector('.search-results');
    const empty = document.querySelector('.search-empty-state');
    const list = document.querySelector('.search-result-list');
    const count = document.querySelector('.result-count');
    if (!results || !list || !empty || !count) return;
    list.innerHTML = matches.map((story) => `<a class="search-result" href="article.html"><img src="assets/images/${story.image}" alt="" loading="lazy"><div><small>${story.category} · ${story.time}</small><b>${story.title}</b><span>${story.author}</span></div></a>`).join('');
    count.textContent = `${matches.length} روایت`;
    results.hidden = false;
    empty.hidden = true;
    if (!matches.length) {
      list.innerHTML = '<div class="no-results">روایتی با این عبارت پیدا نشد. واژه‌ی دیگری را امتحان کنید.</div>';
      count.textContent = '۰ روایت';
    }
  };
  searchForm?.addEventListener('submit', (event) => {
    event.preventDefault();
    const query = queryInput?.value.trim();
    if (!query) { queryInput?.focus(); return; }
    const url = new URL(location.href);
    url.searchParams.set('q', query);
    history.replaceState({}, '', url);
    runSearch(query);
  });
  const initialQuery = new URLSearchParams(location.search).get('q');
  if (initialQuery && queryInput) { queryInput.value = initialQuery; runSearch(initialQuery); }

  const savedList = document.querySelector('.saved-list');
  const savedEmpty = document.querySelector('.saved-empty');
  const renderSaved = () => {
    if (!savedList || !savedEmpty) return;
    const exists = savedStories.has('/article.html#featured');
    savedList.innerHTML = exists ? `<article class="saved-entry"><img src="assets/images/hero-city.jpg" alt="خیابانی آرام در روشنایی غروب"><div><small>جامعه · ۸ دقیقه مطالعه</small><h2><a href="article.html">شهرهای آرام‌تر، زندگی‌های پررنگ‌تر؛ آینده از پیاده‌رو می‌گذرد</a></h2><p>مینا رستگار · روایت ویژه‌ی نبض</p><button class="remove-saved" type="button">حذف از نشان‌شده‌ها</button></div></article>` : '';
    savedEmpty.hidden = exists;
    savedList.querySelector('.remove-saved')?.addEventListener('click', () => {
      savedStories.delete('/article.html#featured');
      localStorage.setItem('nabz-saved', JSON.stringify([...savedStories]));
      renderSaved();
      notify('روایت از نشان‌شده‌ها حذف شد.');
    });
  };
  renderSaved();

  const updateScrollProgress = () => {
    const max = document.documentElement.scrollHeight - window.innerHeight;
    document.documentElement.style.setProperty('--scroll-progress', max > 0 ? String(window.scrollY / max) : '0');
  };
  updateScrollProgress();
  window.addEventListener('scroll', updateScrollProgress, { passive: true });
  window.addEventListener('resize', updateScrollProgress, { passive: true });

  const revealTargets = document.querySelectorAll('.story-card,.focus-band,.pick-card,.article-body>p,.article-body>h2,.author-card,.search-result');
  revealTargets.forEach((element, index) => {
    element.classList.add('reveal');
    element.style.transitionDelay = `${Math.min(index % 4, 3) * 55}ms`;
  });
  if ('IntersectionObserver' in window) {
    const observer = new IntersectionObserver((entries, instance) => {
      entries.forEach((entry) => {
        if (entry.isIntersecting) {
          entry.target.classList.add('is-visible');
          instance.unobserve(entry.target);
        }
      });
    }, { threshold: 0.12, rootMargin: '0px 0px -30px 0px' });
    revealTargets.forEach((element) => observer.observe(element));
  } else revealTargets.forEach((element) => element.classList.add('is-visible'));
})();
